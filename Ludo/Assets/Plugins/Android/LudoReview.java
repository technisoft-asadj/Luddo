package com.devorbit.ludofight;

import android.app.Activity;

import com.google.android.gms.tasks.OnCompleteListener;
import com.google.android.gms.tasks.Task;
import com.google.android.play.core.review.ReviewInfo;
import com.google.android.play.core.review.ReviewManager;
import com.google.android.play.core.review.ReviewManagerFactory;

/** Google Play's in-app rating window. A failure is silent: the game simply carries on. */
public class LudoReview {
    /** Called from Unity. */
    public static void ask(final Activity activity) {
        activity.runOnUiThread(new Runnable() {
            public void run() {
                final ReviewManager manager = ReviewManagerFactory.create(activity);
                manager.requestReviewFlow().addOnCompleteListener(new OnCompleteListener<ReviewInfo>() {
                    public void onComplete(Task<ReviewInfo> task) {
                        if (task.isSuccessful()) manager.launchReviewFlow(activity, task.getResult());
                    }
                });
            }
        });
    }
}
