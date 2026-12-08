package com.devorbit.ludofight;

import android.graphics.Bitmap;
import android.graphics.Canvas;
import android.graphics.Typeface;
import android.text.Layout;
import android.text.StaticLayout;
import android.text.TextPaint;

/**
 * Draws one piece of text with Android's own text engine, which joins Arabic and Urdu letters and orders Hindi and Bengali
 * marks correctly. Returns the picture as ARGB pixels, top row first.
 */
public final class LudoText {
    private LudoText() {}

    /** align: 0 left, 1 centre, 2 right. middle: 0 top, 1 middle, 2 bottom. */
    public static int[] draw(String text, int width, int height, float size, int color, int shadow, int align, int middle, boolean oneLine) {
        TextPaint paint = new TextPaint(TextPaint.ANTI_ALIAS_FLAG);
        paint.setTypeface(Typeface.create(Typeface.DEFAULT, Typeface.BOLD));
        paint.setColor(color);
        if (shadow != 0) paint.setShadowLayer(Math.max(1f, size * 0.08f), 0f, Math.max(1f, size * 0.05f), shadow);

        float smallest = size * 0.35f;
        StaticLayout layout;
        while (true) {
            paint.setTextSize(size);
            layout = build(text, paint, width, align);
            boolean tooTall = layout.getHeight() > height;
            boolean wrapped = oneLine && layout.getLineCount() > 1;
            if ((!tooTall && !wrapped) || size <= smallest) break;
            size *= 0.93f;
        }

        Bitmap bitmap = Bitmap.createBitmap(width, height, Bitmap.Config.ARGB_8888);
        Canvas canvas = new Canvas(bitmap);
        float spare = height - layout.getHeight();
        canvas.translate(0f, middle == 0 ? 0f : middle == 1 ? spare / 2f : spare);
        layout.draw(canvas);
        int[] pixels = new int[width * height];
        bitmap.getPixels(pixels, 0, width, 0, 0, width, height);
        bitmap.recycle();
        return pixels;
    }

    private static StaticLayout build(String text, TextPaint paint, int width, int align) {
        Layout.Alignment alignment = Layout.Alignment.ALIGN_CENTER;
        if (align != 1) {
            // Android's NORMAL/OPPOSITE follow the direction of the writing; the caller means a real side.
            boolean rightToLeft = android.text.TextDirectionHeuristics.ANYRTL_LTR.isRtl(text, 0, text.length());
            alignment = (align == 0) != rightToLeft ? Layout.Alignment.ALIGN_NORMAL : Layout.Alignment.ALIGN_OPPOSITE;
        }
        // a line with any Urdu or Arabic reads right to left, even when it starts with a player's English name
        return StaticLayout.Builder.obtain(text, 0, text.length(), paint, width).setAlignment(alignment).setTextDirection(android.text.TextDirectionHeuristics.ANYRTL_LTR)
                .setIncludePad(true).build();
    }
}
