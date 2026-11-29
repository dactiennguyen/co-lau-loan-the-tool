using System;
using System.IO;
using Games.Core.Auth;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    // The first motion in each atlas contains the standing frame and its offset in a shared canvas.
    sealed class CharacterCreatePreview
    {
        readonly RectTransform canvas;
        readonly Image skin, clothing, eyes, hair;
        readonly Sprite[] hairFrames, faceFrames;
        readonly Vector2[] hairPositions, facePositions;

        public CharacterCreatePreview(RectTransform stage, CharacterCreateArt art)
        {
            canvas = UiKit.Center(UiKit.Node("Character", stage), new Vector2(336, 324));
            skin = UiKit.Image("Skin", canvas, Color.white, CharacterPreview.Circle);
            UiKit.Place(skin.rectTransform, new Rect(104, 40, 140, 138));
            clothing = UiKit.Image("Clothing", canvas, Color.white);
            eyes = UiKit.Image("Eyes", canvas, Color.white);
            hair = UiKit.Image("Hair", canvas, Color.white);
            var bodyFrame = FirstFrame(art.clothing, art.clothingFrames, out var bodyPosition);
            Place(clothing, bodyFrame, bodyPosition);
            hairFrames = new Sprite[art.hair.Length];
            hairPositions = new Vector2[art.hair.Length];
            for (int i = 0; i < hairFrames.Length; i++)
                hairFrames[i] = FirstFrame(art.hair[i], art.hairFrames[i], out hairPositions[i]);
            faceFrames = new Sprite[art.faces.Length];
            facePositions = new Vector2[art.faces.Length];
            for (int i = 0; i < faceFrames.Length; i++)
                faceFrames[i] = FirstFrame(art.faces[i], art.faceFrames[i], out facePositions[i]);
        }

        public void Show(Appearance appearance, CharacterOptionSet options)
        {
            int hairIndex = Mathf.Clamp(appearance.hair, 0, hairFrames.Length - 1);
            int faceIndex = Mathf.Clamp(appearance.face, 0, faceFrames.Length - 1);
            Place(hair, hairFrames[hairIndex], hairPositions[hairIndex]);
            Place(eyes, faceFrames[faceIndex], facePositions[faceIndex]);
            skin.color = UiKit.FromArgb(options.Get(CharacterOptionSet.Skin, appearance.skin).MainColor);
            Color selected = UiKit.FromArgb(options.Get(CharacterOptionSet.HairColor, appearance.hairTint).MainColor);
            hair.color = Color.Lerp(Color.white, selected, 0.7f);
        }

        static void Place(Image image, Sprite sprite, Vector2 position)
        {
            image.sprite = sprite;
            UiKit.Place(image.rectTransform, new Rect(position.x * 2, position.y * 2,
                sprite.rect.width * 2, sprite.rect.height * 2));
            image.raycastTarget = false;
        }

        static Sprite FirstFrame(Sprite atlas, TextAsset metadata, out Vector2 position)
        {
            using var reader = new BinaryReader(new MemoryStream(metadata.bytes));
            int U16() => (reader.ReadByte() << 8) | reader.ReadByte();
            int Signed() { int value = U16(); return value >= 32768 ? value - 65536 : value; }
            reader.ReadByte();
            reader.ReadBytes(4);
            U16();
            int height = U16();
            reader.ReadByte();
            int count = U16();
            var frames = new Rect[count];
            for (int i = 0; i < count; i++)
            {
                int x = U16(), y = U16(), width = U16(), frameHeight = U16();
                frames[i] = new Rect(x, height - y - frameHeight, width, frameHeight);
            }
            reader.ReadByte();
            reader.ReadByte();
            U16();
            U16();
            reader.ReadByte();
            int frame = U16();
            position = new Vector2(Signed(), Signed());
            return Sprite.Create(atlas.texture, frames[frame], new Vector2(.5f, .5f), 100);
        }
    }
}
