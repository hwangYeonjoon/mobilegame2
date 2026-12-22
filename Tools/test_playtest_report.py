import json
import datetime as dt
import tempfile
import unittest
from pathlib import Path
from playtest_report import summarize
class CombatQualityTests(unittest.TestCase):
    def test_run_flow_separates_missing_terminal_manual_end_save_retry_and_replay(self):
        with tempfile.TemporaryDirectory() as directory:
            def event(id, run, kind, subject, seconds=0, intro=True, stage=0, test=False):
                return dict(id=id,run=run,session='s',at=f'2026-12-01T00:{int(id):02d}:00Z',
                            kind=kind,subject=subject,number=stage,value=seconds,intro=intro,
                            version='dev',platform='Android',test=test)
            events=[event('1','one','battle_start','campaign'),
                    event('2','one','battle_milestone','first_enemy',2.5),
                    event('3','one','robot_milestone','parts_ready',40),
                    event('4','one','robot_milestone','first_craft',55),
                    event('5','one','robot_milestone','first_specialized_board',61),
                    event('6','one','battle_terminal','abandoned',100),
                    event('7','one','battle_save','failed',100),
                    event('8','one','battle_end','campaign_loss',100),
                    event('9','two','battle_start','campaign'),
                    event('10','late_consent','robot_milestone','first_craft',20),
                    event('11','','battle_start','campaign'),
                    event('12','qa','battle_start','campaign',test=True)]
            p=Path(directory)/'events.json';p.write_text(json.dumps(dict(participant='p',events=events)))
            flow=summarize([p,p])['linked_battle_flow']
            stage=flow['by_build_platform_stage']['dev / Android / stage_1 / campaign']
            self.assertEqual(stage['started_runs'],2)
            self.assertEqual(stage['terminal_outcomes'],{'abandoned':1})
            self.assertEqual(stage['no_terminal_observed_runs'],1)
            self.assertEqual(stage['save_failure_observed_runs'],1)
            self.assertEqual(stage['saved_result_runs'],1)
            intro=flow['first_observed_intro_by_build_platform']['dev / Android']
            self.assertEqual(intro['started_runs'],1)
            self.assertEqual(intro['later_campaign_observed_participants'],1)
            self.assertEqual(intro['milestones']['first_craft']['within_target_runs'],1)
            self.assertEqual(intro['milestones']['first_specialized_board']['within_target_runs'],0)
            self.assertIsNone(intro['milestones']['first_board']['median_seconds'])

    def test_run_keys_are_scoped_to_participant_and_old_exports_stay_unlinked(self):
        with tempfile.TemporaryDirectory() as directory:
            paths=[]
            for participant, run in [('a','same'),('b','same'),('old','')]:
                p=Path(directory)/participant
                p.write_text(json.dumps(dict(participant=participant,events=[dict(
                    id='1',run=run,at='2026-12-01T00:00:00Z',kind='battle_start',subject='campaign',
                    number=0,value=0,intro=True,version='dev',platform='Android')])))
                paths.append(p)
            result=summarize(paths)
            self.assertEqual(result['battle_starts']['1:campaign'],3)
            row=result['linked_battle_flow']['first_observed_intro_by_build_platform']['dev / Android']
            self.assertEqual(row['participants'],2)
            self.assertEqual(row['later_campaign_observed_participants'],0)

    def test_retention_uses_utc_and_excludes_incomplete_return_day(self):
        with tempfile.TemporaryDirectory() as directory:
            events=[dict(id=str(i),at=at,kind='session',subject='start',number=0)
                    for i,at in enumerate(['2026-12-02T00:30:00+09:00','2026-12-02T18:00:00Z'])]
            p=Path(directory)/'events.json';p.write_text(json.dumps(dict(participant='p',events=events)))
            self.assertIsNone(summarize([p],dt.date(2026,12,2))['observed_retention']['day_1']['rate'])
            self.assertEqual(summarize([p],dt.date(2026,12,3))['observed_retention']['day_1'],
                             {'eligible':1,'returned':1,'rate':1})

    def test_excludes_qa_and_deduplicates_exports_and_separates_builds(self):
        with tempfile.TemporaryDirectory() as directory:
            def event(id,kind,subject,number,value=0,version='0.21.0',test=False):
                return dict(id=id,at='2026-11-06T00:00:00Z',kind=kind,subject=subject,number=number,value=value,version=version,platform='Android',test=test)
            events=[event('1','combat_outcome','machines',2),event('2','feedback','replay_interest',3),event('3','performance','frame_p95_ms',100,33),event('4','combat_outcome','machines',99,test=True),event('5','combat_outcome','machines',0,version='0.20.0')]
            paths=[]
            for name in ('one','duplicate'):
                p=Path(directory)/name;p.write_text(json.dumps(dict(participant='local-test',events=events)));paths.append(p)
            result=summarize(paths);new=result['combat_quality_by_build_platform']['0.21.0 / Android']
            self.assertEqual(new['reported_finished_runs'],1)
            self.assertEqual(new['mean_machines_per_reported_run'],2)
            self.assertEqual(new['replay_interest_responses'],{'3':1})
            self.assertEqual(new['reported_p95_ms_range'],[33,33])
            self.assertEqual(len(result['combat_quality_by_build_platform']),2)
    def test_robot_milestones_are_samples_not_inferred_rates(self):
        with tempfile.TemporaryDirectory() as directory:
            events=[]
            for i, (kind, subject, stage, value, test) in enumerate([
                ('robot_milestone','parts_ready',2,80,False),
                ('robot_milestone','first_craft',2,90,False),
                ('robot_milestone','first_specialized_board',2,120,False),
                ('robot_milestone','first_specialized_board',2,30,True),
                ('robot_discovery','prompt_shown',1,30,False),
                ('robot_discovery','prompt_opened',1,35,False)]):
                events.append(dict(id=str(i),at='2026-11-09T00:00:00Z',kind=kind,subject=subject,number=stage,value=value,test=test,version='0.29.0',platform='Android'))
            p=Path(directory)/'events.json';p.write_text(json.dumps(dict(participant='test',events=events)))
            result=summarize([p,p]);row=result['robot_milestones_by_build_platform_stage']['0.29.0 / Android / stage_2']
            self.assertEqual(row['first_specialized_board']['median_seconds'],120)
            self.assertEqual(row['first_specialized_board']['observed_events'],1)
            self.assertNotIn('first_board',row)
            self.assertEqual(result['robot_discovery_events']['0.29.0 / Android / stage_1']['prompt_opened'],1)
    def test_no_exports_does_not_invent_human_evidence(self):
        result=summarize([])
        self.assertEqual(result['participants'],0)
        self.assertEqual(result['combat_quality_by_build_platform'],{})
        self.assertIsNone(result['observed_retention']['day_1']['rate'])
if __name__=='__main__': unittest.main()
