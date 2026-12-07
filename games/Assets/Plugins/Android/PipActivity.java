package com.ahlt.game;

import android.app.PictureInPictureParams;
import android.content.pm.PackageManager;
import android.content.res.Configuration;
import android.os.Build;
import android.os.Bundle;
import android.util.Log;
import android.util.Rational;
import android.view.View;

import com.unity3d.player.UnityPlayerActivity;

// docs/app/auto-power-saver.md#android-thu-nhỏ-pip
/**
 * Activity chính của game: như UnityPlayerActivity, thêm cửa sổ nổi (Picture-in-Picture). Khi C# báo tự động đang chạy
 * (setWanted(true)) mà người chơi bấm Home hay chuyển app, game thu nhỏ vào góc màn. Unity vẫn chạy trong cửa sổ nổi vì
 * UnityPlayer.onPause bỏ qua khi isInMultiWindowMode() (PiP là một dạng nhiều cửa sổ), chỉ dừng ở onStop (đóng cửa sổ nổi,
 * tắt màn). Android 8–11 vào PiP ở onUserLeaveHint; Android 12+ dùng setAutoEnterEnabled.
 */
public class PipActivity extends UnityPlayerActivity {
    static final String TAG = "AhltPip";
    /** Android giới hạn tỉ lệ cửa sổ nổi trong [1 : 2,39, 2,39 : 1]. */
    static final int RatioMax = 239, RatioBase = 100;

    static PipActivity sActive;
    static volatile boolean sWanted;
    static volatile boolean sInPip;

    @Override
    protected void onCreate(Bundle bundle) {
        super.onCreate(bundle);
        sActive = this;
        // Android 12+ vào cửa sổ nổi bằng tham số đặt sẵn: màn đổi cỡ (xoay, chế độ dọc) thì tính lại tỉ lệ.
        getWindow().getDecorView().addOnLayoutChangeListener((v, l, t, r, b, ol, ot, or, ob) -> {
            if (sWanted && !sInPip && Build.VERSION.SDK_INT >= Build.VERSION_CODES.S && (r - l != or - ol || b - t != ob - ot)) applyParams();
        });
    }

    @Override
    protected void onDestroy() {
        if (sActive == this) sActive = null;
        super.onDestroy();
    }

    /** C#: tự động đang chạy (không tạm dừng) thì ra ngoài sẽ thu nhỏ. */
    public static void setWanted(boolean wanted) {
        sWanted = wanted;
        final PipActivity a = sActive;
        if (a == null || Build.VERSION.SDK_INT < Build.VERSION_CODES.S) return;
        a.runOnUiThread(a::applyParams);
    }

    /** C#: game đang ở cửa sổ nổi. */
    public static boolean inPip() {
        return sInPip;
    }

    boolean supported() {
        return Build.VERSION.SDK_INT >= Build.VERSION_CODES.O
            && getPackageManager().hasSystemFeature(PackageManager.FEATURE_PICTURE_IN_PICTURE);
    }

    PictureInPictureParams params() {
        PictureInPictureParams.Builder b = new PictureInPictureParams.Builder().setAspectRatio(ratio());
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.S) b.setAutoEnterEnabled(sWanted).setSeamlessResizeEnabled(false);
        return b.build();
    }

    void applyParams() {
        if (!supported()) return;
        try {
            setPictureInPictureParams(params());
        } catch (Exception e) {
            Log.w(TAG, "setPictureInPictureParams: " + e);
        }
    }

    /** Tỉ lệ cửa sổ nổi = tỉ lệ màn game hiện tại (ngang hay dọc), kẹp trong giới hạn của Android. */
    Rational ratio() {
        View v = getWindow().getDecorView();
        int w = v.getWidth(), h = v.getHeight();
        if (w <= 0 || h <= 0) return new Rational(16, 9);
        if ((long) w * RatioBase > (long) h * RatioMax) return new Rational(RatioMax, RatioBase);
        if ((long) h * RatioBase > (long) w * RatioMax) return new Rational(RatioBase, RatioMax);
        return new Rational(w, h);
    }

    /**
     * Unity đang chạy dù Activity đã onPause: onPause lúc đang nhiều cửa sổ (UnityPlayer.onPause bỏ qua), hay vào cửa sổ nổi
     * (onPictureInPictureModeChanged gọi UnityPlayer.onResume).
     */
    boolean mLiveWhilePaused;

    @Override
    protected void onPause() {
        super.onPause();
        mLiveWhilePaused = isInMultiWindowMode();
    }

    @Override
    protected void onResume() {
        super.onResume();
        mLiveWhilePaused = false;
    }

    /**
     * Đóng cửa sổ nổi: Android thường đã đưa Activity về toàn màn trước onStop nên UnityPlayer.onStop (chỉ dừng khi còn nhiều cửa
     * sổ) cũng bỏ qua, Unity sẽ chạy tiếp không có màn. Trường hợp đó dừng Unity ở đây; mở lại app thì onResume chạy lại như thường.
     */
    @Override
    protected void onStop() {
        super.onStop();
        if (mLiveWhilePaused && !isInMultiWindowMode() && mUnityPlayer != null) mUnityPlayer.pause();
        mLiveWhilePaused = false;
    }

    @Override
    protected void onUserLeaveHint() {
        super.onUserLeaveHint();
        if (!sWanted || !supported() || Build.VERSION.SDK_INT >= Build.VERSION_CODES.S) return;
        try {
            enterPictureInPictureMode(params());
        } catch (Exception e) {
            Log.w(TAG, "enterPictureInPictureMode: " + e);
        }
    }

    @Override
    public void onPictureInPictureModeChanged(boolean inPip, Configuration config) {
        super.onPictureInPictureModeChanged(inPip, config);
        sInPip = inPip;
        // Phòng khi onPause chạy trước lúc Activity được tính là nhiều cửa sổ (Unity đã dừng): UnityPlayer.onResume chỉ chạy lại
        // khi vừa chuyển sang nhiều cửa sổ (isMultiWindowModeChangedToTrue), không thì không làm gì.
        if (inPip && mUnityPlayer != null) {
            mUnityPlayer.onResume();
            mLiveWhilePaused = true;
        }
    }
}
