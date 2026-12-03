using Microsoft.Extensions.Configuration;
using ScrapGuard.Core;
using ScrapGuard.Server;
static class ReleaseChecks
{
    public static void Run(Action<bool,string> check)
    {
        ClientRelease Make(params (string,string)[] values)=>new(new ConfigurationBuilder().AddInMemoryCollection(values.Select(v=>new KeyValuePair<string,string?>(v.Item1,v.Item2))).Build());
        var release=Make();check(release.Policy.latestBuild==AppRelease.Build && release.Policy.minimumBuild==AppRelease.MinimumBuild && !release.Policy.playAvailable,"release defaults match packaged app and unpublished Play state");
        check(release.Accepts(AppRelease.Build.ToString(),Combat.RulesVersion.ToString()),"matching build and rules accepted");
        foreach(string build in new[]{"", "-1", "0", "13", "14,15", "2147483648"})check(!release.Accepts(build,Combat.RulesVersion.ToString()),"legacy or invalid build header rejected "+build);
        check(!release.Accepts("14","10"),"incompatible rules rejected before account mutation");
        var optional=Make(("CLIENT_LATEST_BUILD",(AppRelease.Build+1).ToString()),("CLIENT_MIN_BUILD",AppRelease.MinimumBuild.ToString()),("CLIENT_LATEST_VERSION","0.45.0"));
        check(optional.Accepts(AppRelease.Build.ToString(),Combat.RulesVersion.ToString()) && ReleaseRules.Evaluate(optional.Policy,AppRelease.Build,Combat.RulesVersion)==UpdateRequirement.Recommended,"compatible later build can remain optional above the data compatibility floor");
        check(!release.Accepts((AppRelease.MinimumBuild-1).ToString(),Combat.RulesVersion.ToString()),"old character catalog cannot receive expanded account data");
        bool oldMinimum=false;try{Make(("CLIENT_MIN_BUILD","43"));}catch(InvalidOperationException){oldMinimum=true;}
        check(oldMinimum,"server configuration cannot weaken the character compatibility floor");
        bool oldPublished=false;try{Make(("CLIENT_LATEST_BUILD","47"),("CLIENT_MIN_BUILD","47"),("CLIENT_LATEST_VERSION","0.43.0"));}catch(InvalidOperationException){oldPublished=true;}
        check(oldPublished,"incompatible character update cannot masquerade as a backend-only hotfix");
        bool invalid=false;try{Make(("CLIENT_MIN_BUILD","99"));}catch(InvalidOperationException){invalid=true;}check(invalid,"invalid rollout configuration fails server startup");
        check(ClientRelease.Exempt("/v1/release","GET") && ClientRelease.Exempt("/health/ready","GET") && ClientRelease.Exempt("/v1/account","DELETE"),"release health and account deletion remain reachable");
        check(!ClientRelease.Exempt("/v1/commands","POST") && !ClientRelease.Exempt("/v1/auth/guest","POST") && !ClientRelease.Exempt("/v1/commerce/verify","POST"),"commands registration and commerce cannot bypass version gate");
    }
}
