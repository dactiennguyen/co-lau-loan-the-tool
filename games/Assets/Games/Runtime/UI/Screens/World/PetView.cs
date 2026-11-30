using Games.Core.Art;
using Games.Core.Specs;
using Games.Core.World;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    sealed class PetView
    {
        readonly RectTransform _root;
        readonly RawImage _image;
        readonly float _unit;
        readonly PetSheet _sheet;

        public PetView(RectTransform parent, int petId, float unit, long ownerId)
        {
            _unit = unit;
            _root = UiKit.Node("Pet " + petId, parent);
            _root.anchorMin = _root.anchorMax = _root.pivot = new Vector2(0, 1);
            _root.sizeDelta = Vector2.zero;
            CharacterExtraArt art = CharacterExtraArt.Load();
            Texture2D texture = null;
            _sheet = art != null ? art.PetSheet(petId, out texture) : null;
            if (_sheet == null || texture == null || _sheet.BaseIndex < 0 || _sheet.MoveIndex < 0) return;
            Model = new Pet(_sheet, ownerId);
            _image = new GameObject("Frame", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage)).GetComponent<RawImage>();
            _image.rectTransform.SetParent(_root, false);
            _image.rectTransform.anchorMin = _image.rectTransform.anchorMax = _image.rectTransform.pivot = new Vector2(0, 1);
            _image.texture = texture;
            _image.raycastTarget = false;
        }

        public Pet Model { get; }
        public RectTransform Root => _root;
        public bool Drawn => _image != null;

        public void Spawn(PetOwner owner, MapLayout map)
        {
            if (Model == null) return;
            Model.Tick(owner, map);
            Render(1);
        }

        public void Step(PetOwner owner, MapLayout map) => Model?.Tick(owner, map);

        public void Render(float alpha)
        {
            if (Model == null || _image == null) return;
            PetFrame f = _sheet.Frames[Model.Frame];
            float w = f.Width / (float)_sheet.Width, h = f.Height / (float)_sheet.Height;
            float u = f.X / (float)_sheet.Width, v = 1 - (f.Y + f.Height) / (float)_sheet.Height;
            _image.uvRect = Model.Mirrored ? new Rect(u + w, v, -w, h) : new Rect(u, v, w, h);
            float s = PetSpec.UnitsPerPetPixel * _unit;
            _image.rectTransform.sizeDelta = new Vector2(f.Width, f.Height) * s;
            _image.rectTransform.anchoredPosition = new Vector2(-f.AnchorX, f.AnchorY) * s;
            Place(Model.DrawX(alpha), Model.DrawY(alpha));
        }

        public void Place(float x, float y) => _root.anchoredPosition = new Vector2(x, -y) * _unit;

        public void Destroy() => Object.Destroy(_root.gameObject);
    }
}
