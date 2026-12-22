"""Aggregate explicitly exported playtest files; no network access or account identifiers."""
import argparse
import collections
import datetime as dt
import json
import statistics
from pathlib import Path


def event_time(event):
    value = dt.datetime.fromisoformat(event['at'].replace('Z', '+00:00'))
    # Legacy exports without an offset were written in UTC.
    return value.replace(tzinfo=value.tzinfo or dt.timezone.utc).astimezone(dt.timezone.utc)


def linked_battles(people):
    """Only join explicit local run keys; never guess from adjacent events."""
    runs = []
    for participant, indexed in people.items():
        by_run = collections.defaultdict(list)
        for event in indexed.values():
            if event.get('run'):
                by_run[event['run']].append(event)
        for events in by_run.values():
            events.sort(key=event_time)
            starts = [e for e in events if e['kind'] == 'battle_start']
            if not starts:
                continue  # Consent started late, or the retained export is incomplete.
            start = starts[0]
            events = [e for e in events if event_time(e) >= event_time(start)]
            terminal = next((e for e in events if e['kind'] == 'battle_terminal'
                             and e['subject'] in ('win', 'loss', 'abandoned')), None)
            milestones = {}
            for event in events:
                if event['kind'] not in ('robot_milestone', 'battle_milestone'):
                    continue
                value = event.get('value')
                if isinstance(value, (int, float)) and 0 <= value <= 3600:
                    milestones.setdefault(event['subject'], value)
            runs.append(dict(participant=participant, start=start, terminal=terminal,
                             milestones=milestones,
                             saved=any(e['kind'] == 'battle_end' for e in events),
                             save_failed=any(e['kind'] == 'battle_save' and e['subject'] == 'failed' for e in events)))
    return sorted(runs, key=lambda r: event_time(r['start']))


def flow_summary(runs):
    outcomes = collections.Counter(r['terminal']['subject'] for r in runs if r['terminal'])
    milestones = {}
    for name, target in (('first_enemy', 3), ('parts_ready', 60), ('first_craft', 60),
                         ('first_board', 60), ('first_specialized_board', 60)):
        values = [r['milestones'][name] for r in runs if name in r['milestones']]
        milestones[name] = dict(observed_runs=len(values), target_seconds=target,
                                within_target_runs=sum(v <= target for v in values),
                                median_seconds=statistics.median(values) if values else None)
    return dict(started_runs=len(runs), participants=len({r['participant'] for r in runs}),
                terminal_outcomes=dict(outcomes), terminal_observed_runs=sum(outcomes.values()),
                no_terminal_observed_runs=len(runs)-sum(outcomes.values()),
                saved_result_runs=sum(r['saved'] for r in runs),
                save_failure_observed_runs=sum(r['save_failed'] for r in runs),
                milestones=milestones)


def journey_report(people):
    runs = linked_battles(people)
    stages, intros = collections.defaultdict(list), collections.defaultdict(list)
    first_intro = {}
    for run in runs:
        start = run['start']
        build = (start.get('version') or 'unknown') + ' / ' + (start.get('platform') or 'unknown')
        stages[build + ' / stage_' + str(start['number']+1) + ' / ' + start['subject']].append(run)
        if start.get('intro') and start['subject'] == 'campaign' and run['participant'] not in first_intro:
            first_intro[run['participant']] = run
            intros[build].append(run)
    first = {}
    for build, cohort in intros.items():
        row = flow_summary(cohort)
        row['later_campaign_observed_participants'] = sum(any(
            other['participant'] == run['participant'] and other['start']['subject'] == 'campaign'
            and event_time(other['start']) > event_time(run['start']) for other in runs) for run in cohort)
        first[build] = row
    return dict(by_build_platform_stage={key: flow_summary(group) for key, group in stages.items()},
                first_observed_intro_by_build_platform=first)


def summarize(paths, as_of=None):
    people = collections.defaultdict(dict)
    excluded = 0
    for path in paths:
        data = json.loads(Path(path).read_text())
        participant = data.get('participant')
        if not participant:
            continue
        for event in data.get('events', []):
            if event.get('test'):
                excluded += 1
                continue
            if event.get('id'):
                people[participant][event['id']] = event
    robot_samples = collections.defaultdict(lambda: collections.defaultdict(list))
    discovery = collections.defaultdict(collections.Counter)
    counts = collections.Counter()
    groups = collections.defaultdict(set)
    gems_in = gems_out = 0
    starts, ends = collections.Counter(), collections.Counter()
    days = []
    cohorts = collections.defaultdict(lambda: {"participants": set(), "finished_runs": 0, "machines": [], "frame_p95_ms": [], "replay_interest_responses": collections.Counter()})
    for participant, indexed in people.items():
        observed = set()
        for event in indexed.values():
            when = event_time(event).date()
            observed.add(when)
            cohort = cohorts[(event.get('version') or 'unknown') + ' / ' + (event.get('platform') or 'unknown')]
            cohort['participants'].add(participant)
            if event['kind'] == 'combat_outcome' and event['subject'] == 'machines':
                cohort['finished_runs'] += 1
                cohort['machines'].append(event.get('number', 0))
            if event['kind'] == 'performance' and event['subject'] == 'frame_p95_ms' and event.get('number', 0) > 0:
                cohort['frame_p95_ms'].append(event.get('value', 0))
            if event['kind'] == 'feedback' and event['subject'] == 'replay_interest':
                cohort['replay_interest_responses'][str(event.get('number'))] += 1
            robot_key = (event.get('version') or 'unknown') + ' / ' + (event.get('platform') or 'unknown') + ' / stage_' + str(event.get('number', 0))
            if event['kind'] == 'robot_milestone' and event['subject'] in ('parts_ready', 'first_craft', 'first_board', 'first_specialized_board'):
                value = event.get('value')
                if isinstance(value, (int, float)) and 0 <= value <= 600:
                    robot_samples[robot_key][event['subject']].append(value)
            if event['kind'] == 'robot_discovery':
                discovery[robot_key][event['subject']] += 1
            key = event['kind'] + ':' + event['subject']
            counts[key] += 1
            groups[key].add(participant)
            if event['kind'] == 'economy' and event['subject'] == 'gems':
                amount = event['number']
                gems_in += max(0, amount)
                gems_out += max(0, -amount)
            if event['kind'] == 'battle_start':
                starts[str(event['number'] + 1) + ':' + event['subject']] += 1
            if event['kind'] == 'battle_end':
                ends[str(event['number'] + 1) + ':' + event['subject']] += 1
        if observed:
            days.append(observed)
    cutoff = as_of or dt.datetime.now(dt.timezone.utc).date()
    retention = {}
    for offset in (1, 7):
        mature = [d for d in days if min(d) + dt.timedelta(days=offset) < cutoff]
        returned = sum(min(d) + dt.timedelta(days=offset) in d for d in mature)
        retention['day_' + str(offset)] = {'eligible': len(mature), 'returned': returned,
            'rate': returned / len(mature) if mature else None}
    quality = {}
    for key, cohort in cohorts.items():
        machines = cohort['machines']; frames = cohort['frame_p95_ms']
        quality[key] = {'participants': len(cohort['participants']), 'reported_finished_runs': cohort['finished_runs'],
            'runs_with_machine': sum(n > 0 for n in machines),
            'mean_machines_per_reported_run': sum(machines) / len(machines) if machines else None,
            'reported_p95_ms_range': [min(frames), max(frames)] if frames else None,
            'replay_interest_responses': dict(cohort['replay_interest_responses'])}
    robot_summary = {key: {name: {'observed_events': len(values), 'median_seconds': statistics.median(values), 'range_seconds': [min(values), max(values)]} for name, values in samples.items()} for key, samples in robot_samples.items()}
    return {'linked_battle_flow': journey_report(people), 'robot_milestones_by_build_platform_stage': robot_summary, 'robot_discovery_events': {key: dict(values) for key, values in discovery.items()}, 'combat_quality_by_build_platform': quality, 'participants': len(days), 'excluded_test_events': excluded,
            'events': dict(counts), 'interested_participants': {k: len(v) for k, v in groups.items() if 'interest:' in k},
            'gems_earned': gems_in, 'gems_spent': gems_out,
            'battle_starts': dict(starts), 'battle_ends': dict(ends),
            'observed_retention': retention,
            'limits': 'Linked flow includes only explicit run keys with an observed start. First observed intro is one retained campaign intro per participant, not a verified new install. Later campaign means a later observed start (including retries), not proven immediate replay intent. Missing terminals/milestones are unobserved, not proven quits/failures; explicit abandoned is a manual end. Saved results and local terminal outcomes are separate. Old exports remain event samples and are excluded from linked flow. Robot milestone times outside linked flow are event samples, not completion rates. parts_ready means any uncrafted design; observed at approximately 0.25-second intervals. First enemy means an enemy in simulation, not verified on-screen contact. Timing is simulation time, excluding pauses and menus. An unprompted workshop open does not prove independent button discovery. Opt-in sample; UTC first observed activity day is not installation day. 14-day local retention, voluntary exports and consent changes can bias results. Interest is not a cash purchase; cosmetic_purchase uses game gems. Replay-interest responses are intentions, not measured retention; per-run p95 is capped at 250 ms and is not a population percentile.'}

if __name__ == '__main__':
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('files', nargs='+', type=Path)
    p.add_argument('--output', type=Path)
    args = p.parse_args()
    report = json.dumps(summarize(args.files), ensure_ascii=False, indent=2)
    if args.output:
        args.output.parent.mkdir(parents=True, exist_ok=True)
        args.output.write_text(report + '\n')
    else:
        print(report)
