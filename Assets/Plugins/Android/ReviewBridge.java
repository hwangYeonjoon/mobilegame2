package com.scrapguard.mobile;
import android.app.Activity;
import com.google.android.play.core.review.ReviewInfo;
import com.google.android.play.core.review.ReviewManager;
import com.google.android.play.core.review.ReviewManagerFactory;
import com.unity3d.player.UnityPlayer;

// Google Play In-App Review. Play decides whether the sheet is actually shown (quota), and never reports
// whether the person rated, so the result is only "flow finished" or "error".
public final class ReviewBridge {
    public static void request(final String receiver) {
        final Activity activity=UnityPlayer.currentActivity;
        if(activity==null)return;
        activity.runOnUiThread(() -> {
            final ReviewManager manager=ReviewManagerFactory.create(activity);
            manager.requestReviewFlow().addOnCompleteListener(request -> {
                if(!request.isSuccessful()){UnityPlayer.UnitySendMessage(receiver,"OnReviewFlowDone","error");return;}
                ReviewInfo info=request.getResult();
                manager.launchReviewFlow(activity,info).addOnCompleteListener(flow -> UnityPlayer.UnitySendMessage(receiver,"OnReviewFlowDone","done"));
            });
        });
    }
}
