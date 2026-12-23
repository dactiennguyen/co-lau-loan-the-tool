package com.tnsq.game;

import android.content.ContentResolver;
import android.content.ContentValues;
import android.content.Context;
import android.media.MediaScannerConnection;
import android.net.Uri;
import android.os.Build;
import android.os.Environment;
import android.provider.MediaStore;
import android.util.Log;

import java.io.File;
import java.io.FileOutputStream;
import java.io.OutputStream;

/**
 * Lưu một ảnh PNG vào thư viện ảnh (C#: Games.PhotoSaver). Android 10+ ghi qua MediaStore, không cần quyền; Android 7-9 ghi thẳng vào
 * thư mục Pictures, cần WRITE_EXTERNAL_STORAGE (C# xin trước khi gọi).
 */
public final class PhotoSaver {
    static final String TAG = "TnsqPhoto";

    private PhotoSaver() { }

    public static boolean save(Context context, byte[] png, String name, String folder) {
        try {
            return Build.VERSION.SDK_INT >= Build.VERSION_CODES.Q ? insert(context, png, name, folder) : write(context, png, name, folder);
        } catch (Exception e) {
            Log.w(TAG, "save: " + e);
            return false;
        }
    }

    static boolean insert(Context context, byte[] png, String name, String folder) throws Exception {
        ContentResolver resolver = context.getContentResolver();
        ContentValues v = new ContentValues();
        v.put(MediaStore.Images.Media.DISPLAY_NAME, name);
        v.put(MediaStore.Images.Media.MIME_TYPE, "image/png");
        v.put(MediaStore.Images.Media.RELATIVE_PATH, Environment.DIRECTORY_PICTURES + "/" + folder);
        v.put(MediaStore.Images.Media.IS_PENDING, 1);
        Uri uri = resolver.insert(MediaStore.Images.Media.getContentUri(MediaStore.VOLUME_EXTERNAL_PRIMARY), v);
        if (uri == null) return false;
        try (OutputStream out = resolver.openOutputStream(uri)) {
            if (out == null) throw new java.io.IOException("openOutputStream");
            out.write(png);
        } catch (Exception e) {
            resolver.delete(uri, null, null);
            throw e;
        }
        v.clear();
        v.put(MediaStore.Images.Media.IS_PENDING, 0);
        resolver.update(uri, v, null, null);
        return true;
    }

    static boolean write(Context context, byte[] png, String name, String folder) throws Exception {
        File dir = new File(Environment.getExternalStoragePublicDirectory(Environment.DIRECTORY_PICTURES), folder);
        if (!dir.isDirectory() && !dir.mkdirs()) return false;
        File file = new File(dir, name);
        try (FileOutputStream out = new FileOutputStream(file)) {
            out.write(png);
        }
        MediaScannerConnection.scanFile(context, new String[] { file.getPath() }, new String[] { "image/png" }, null);
        return true;
    }
}
