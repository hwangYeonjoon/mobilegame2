using System;
using UnityEngine;
namespace ScrapGuard
{
    public partial class GameApp
    {
        // Ask for a Play rating at a good moment: after winning campaign operation 03 or later.
        // Local cap: at most 3 requests, 30 days apart. Play applies its own quota on top of this.
        const string ReviewCountKey="scrapguard.review.count",ReviewLastKey="scrapguard.review.last";
        const int ReviewMinStage=2,ReviewMaxRequests=3,ReviewGapDays=30;

        void MaybeRequestReview(bool won,int stage)
        {
            if(!won||stage<ReviewMinStage||smokeActive)return;
            int count=PlayerPrefs.GetInt(ReviewCountKey,0);
            if(count>=ReviewMaxRequests)return;
            long now=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            long last=long.TryParse(PlayerPrefs.GetString(ReviewLastKey,"0"),out var parsed)?parsed:0;
            if(last>0&&now-last<ReviewGapDays*86400L)return;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using(var bridge=new AndroidJavaClass("com.scrapguard.mobile.ReviewBridge"))bridge.CallStatic("request",gameObject.name);
                PlayerPrefs.SetInt(ReviewCountKey,count+1);PlayerPrefs.SetString(ReviewLastKey,now.ToString());PlayerPrefs.Save();
                Track("review_prompt","request",stage);
            }
            catch(AndroidJavaException){Track("review_prompt","bridge_error",stage);}
#endif
        }
        public void OnReviewFlowDone(string status){Track("review_prompt",status=="done"?"flow_done":"flow_error");}
    }
}
