package com.maxorleans55.christmasatlegon;

import android.os.Bundle;
import androidx.core.splashscreen.SplashScreen;
import com.getcapacitor.BridgeActivity;

public class MainActivity extends BridgeActivity {
    @Override
    public void onCreate(Bundle savedInstanceState) {
        // Dismiss the system launch screen straight away (no icon, no fade),
        // so the in-app animated logo intro starts as soon as the app is tapped.
        SplashScreen splash = SplashScreen.installSplashScreen(this);
        splash.setKeepOnScreenCondition(() -> false);
        splash.setOnExitAnimationListener(provider -> provider.remove());
        super.onCreate(savedInstanceState);
    }
}
