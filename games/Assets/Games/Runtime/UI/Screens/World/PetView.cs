using Games.Core.Art;
using Games.Core.Map;
using Games.Core.Pet;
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
        RectTransform _back, _front;

        public PetView(RectTransform parent, int petId, float unit, long ownerId)
        {
            _unit = unit;
            PetId = petId;
            _root = UiKit.Node("Pet " + petId, parent);
            _root.anchorMin = _root.anchorMax = _root.pivot = new Vector2(0, 1);
            _root.sizeDelta = Vector2.zero;
            CharacterExtraArt art = CharacterExtraArt.Load();
            Texture2D texture = null;
            _sheet = art != null ? art.PetSheet(petId, out texture) : null;
            if (_sheet == null || texture == null || _sheet.BaseIndex < 0 || _sheet.MoveIndex < 0) return;
            Model = new Pet(_sheet, ownerId);
            Model.Animator.Reactive = true;
            _image = new GameObject("Frame", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage)).GetComponent<RawImage>();
            _image.rectTransform.SetParent(_root, false);
            _image.rectTransform.anchorMin = _image.rectTransform.anchorMax = _image.rectTransform.pivot = new Vector2(0, 1);
            _image.texture = texture;
            _image.raycastTarget = false;
        }

        public int PetId { get; }
        public Pet Model { get; }
        public RectTransform Root => _root;
        public bool Drawn => _image != null;

        /// <summary>
        /// Map pets: turn on the remake-only play around a still owner, and let a flying loop's near half draw in
        /// <paramref name="front"/> (a layer above the characters) instead of the usual layer behind them.
        /// </summary>
        public void MapExtras(RectTransform front)
        {
            if (Model == null) return;
            Model.Playful = true;
            _back = _root.parent as RectTransform;
            _front = front;
        }

        public void Cue(string cue) => Model?.Cue(cue);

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
            Layer();
            Place(Model.DrawX(alpha), Model.DrawY(alpha));
        }

        void Layer()
        {
            if (_front == null || _back == null) return;
            RectTransform want = Model.InFront ? _front : _back;
            if (_root.parent != want) _root.SetParent(want, false);
        }

        public void Place(float x, float y) => _root.anchoredPosition = new Vector2(x, -y) * _unit;

        public void Destroy() => Object.Destroy(_root.gameObject);
    }
}
