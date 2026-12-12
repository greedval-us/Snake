package com.alexgreed.snakewords.analytics;

import android.os.Bundle;
import androidx.annotation.Keep;
import com.google.firebase.FirebaseApp;
import com.google.firebase.analytics.FirebaseAnalytics;

@Keep
public final class GameAnalyticsBridge {
    private GameAnalyticsBridge() {}

    public static void log(String eventName, String gameMode, int campaignLevel,
                           String failureReason, boolean boostActive) {
        Bundle parameters = new Bundle();
        parameters.putString("game_mode", gameMode);
        if (campaignLevel > 0) {
            parameters.putString("campaign_level", "level_" + campaignLevel);
        }
        if (!failureReason.isEmpty()) {
            parameters.putString("failure_reason", failureReason);
            if (!"timeout".equals(failureReason)) {
                parameters.putString("boost_active", boostActive ? "on" : "off");
            }
        }

        FirebaseAnalytics.getInstance(FirebaseApp.getInstance().getApplicationContext())
                .logEvent(eventName, parameters);
    }
}
