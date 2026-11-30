using System.Collections.Generic;
using Games.Core.Art;
using Games.Core.Auth;
using Games.Core.Specs;
using Games.Core.World;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    sealed class PetView
    {
        readonly RectTransform _root;
        readonly RawImage _image;
        readonly float _unit;
        readonly PetFrame? _frame;
        readonly PetSheet _sheet;

        public PetView(RectTransform parent, int petId, float unit)
        {
            _unit = unit;
            _root = UiKit.Node("Pet " + petId, parent);
            _root.anchorMin = _root.anchorMax = _root.pivot = new Vector2(0, 1);
            _root.sizeDelta = Vector2.zero;
            CharacterExtraArt art = CharacterExtraArt.Load();
            Texture2D texture = null;
            _sheet = art != null ? art.PetSheet(petId, out texture) : null;
            _frame = _sheet?.BaseFrame();
            if (_sheet == null || !_frame.HasValue || texture == null) return;
            PetFrame f = _frame.Value;
            _image = new GameObject("Frame", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage)).GetComponent<RawImage>();
            _image.rectTransform.SetParent(_root, false);
            _image.rectTransform.anchorMin = _image.rectTransform.anchorMax = _image.rectTransform.pivot = new Vector2(0, 1);
            _image.texture = texture;
            _image.raycastTarget = false;
            _image.uvRect = new Rect(f.X / (float)_sheet.Width, 1 - (f.Y + f.Height) / (float)_sheet.Height, f.Width / (float)_sheet.Width, f.Height / (float)_sheet.Height);
            float s = PetSpec.Open.UnitsPerPetPixel * _unit;
            _image.rectTransform.sizeDelta = new Vector2(f.Width, f.Height) * s;
            _image.rectTransform.anchoredPosition = new Vector2(-f.AnchorX, f.AnchorY) * s;
        }

        public RectTransform Root => _root;
        public bool Drawn => _image != null;

        public void Place(float x, float y) => _root.anchoredPosition = new Vector2(x, -y) * _unit;

        public void Destroy() => Object.Destroy(_root.gameObject);
    }

    sealed class PlayerView
    {
        readonly RectTransform _stage;
        readonly CharacterRig _rig;
        readonly PetView _pet;
        readonly PlayerTrack _track = new PlayerTrack();
        readonly float _unit;
        int _state = -1;

        public PlayerView(RectTransform parent, RectTransform petParent, MapPlayer p, MapLayout layout, CharacterOptionSet options, float unit)
        {
            Id = p.Id;
            _unit = unit;
            _stage = UiKit.Node("Player " + p.Id, parent);
            _stage.anchorMin = _stage.anchorMax = new Vector2(0, 1);
            _stage.sizeDelta = Vector2.zero;
            CharacterSheets sheets = CharacterSheets.Load();
            CharacterRecord look = p.Look ?? new CharacterRecord();
            if (sheets != null)
            {
                _rig = new CharacterRig(_stage, sheets, MapViewSpec.PictureScale * unit) { FacingRight = p.FacingRight };
                _rig.SetAnchor(MapViewSpec.Anchor.Left, MapViewSpec.Anchor.Right);
                CharacterLook l = CharacterRig.Look(look, options);
                _rig.Show(l, options.Get(CharacterOptionSet.HairColor, look.appearance.hairTint), options.Get(CharacterOptionSet.Skin, look.appearance.skin), HudPrefs.OtherWeaponFx);
                _rig.ShowLabel(look.name, false, look.clan);
            }
            _track.Push(new PlayerMove { Id = p.Id, X = p.X, Y = p.Y, State = p.State, FacingRight = p.FacingRight, TimeMs = long.MinValue / 2 });
            float feetX = MapPlayer.FeetX(p.X), feetY = MapPlayer.FeetY(p.Y);
            if (PetSpec.Valid(look.pet))
            {
                _pet = new PetView(petParent, look.pet, unit);
                (int x, int y) = PetPlacement.Spawn(layout, feetX, feetY, p.FacingRight);
                _pet.Place(x, y);
            }
            Place(feetX, feetY);
            Pose(p.State, p.FacingRight);
        }

        public int Id { get; }
        public CharacterRig Rig => _rig;
        public PetView Pet => _pet;
        public Vector2 Feet { get; private set; }

        public void Push(PlayerMove m) => _track.Push(m);

        public void Update(long nowMs)
        {
            PlayerPose pose = _track.Sample(nowMs);
            Place(MapPlayer.FeetX(pose.X), MapPlayer.FeetY(pose.Y));
            Pose(pose.State, pose.FacingRight);
        }

        void Place(float feetX, float feetY)
        {
            Feet = new Vector2(feetX, feetY);
            _stage.anchoredPosition = new Vector2(feetX, -feetY) * _unit;
        }

        void Pose(int state, bool right)
        {
            if (_rig == null) return;
            _rig.FacingRight = right;
            if (state == _state) return;
            _state = state;
            _rig.Play(PlayerTrack.Motion(state), PlayerTrack.Steps(state), PlayerTrack.Loops(state));
        }

        public void Destroy()
        {
            Object.Destroy(_stage.gameObject);
            _pet?.Destroy();
        }
    }

    sealed class MapPlayerLayer
    {
        readonly RectTransform _root, _pets;
        readonly MapData _map;
        readonly IPlayerFeed _feed;
        readonly float _unit;
        readonly Dictionary<int, PlayerView> _players = new Dictionary<int, PlayerView>();
        readonly List<MapPlayer> _entered = new List<MapPlayer>();
        readonly List<PlayerMove> _moved = new List<PlayerMove>();
        readonly List<int> _left = new List<int>();
        PetView _heroPet;

        public MapPlayerLayer(RectTransform world, MapData map, IPlayerFeed feed, float unit)
        {
            _map = map;
            _feed = feed;
            _unit = unit;
            _pets = Node("Pets", world);
            _root = Node("Players", world);
        }

        static RectTransform Node(string name, RectTransform parent)
        {
            RectTransform r = UiKit.Node(name, parent);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1);
            r.anchoredPosition = Vector2.zero;
            r.sizeDelta = Vector2.zero;
            return r;
        }

        public CharacterOptionSet Options = CharacterOptionSet.Default();
        public IReadOnlyDictionary<int, PlayerView> Players => _players;
        public PetView HeroPet => _heroPet;

        public void ShowHeroPet(int petId, Vector2 feet, bool facingRight)
        {
            _heroPet?.Destroy();
            _heroPet = null;
            if (!PetSpec.Valid(petId)) return;
            _heroPet = new PetView(_pets, petId, _unit);
            (int x, int y) = PetPlacement.Spawn(_map.layout, feet.x, feet.y, facingRight);
            _heroPet.Place(x, y);
        }

        public void Update(long nowMs)
        {
            if (_feed == null) return;
            _entered.Clear();
            _moved.Clear();
            _left.Clear();
            _feed.Poll(nowMs, _entered, _moved, _left);
            foreach (int id in _left)
                if (_players.TryGetValue(id, out PlayerView v))
                {
                    v.Destroy();
                    _players.Remove(id);
                }
            foreach (MapPlayer p in _entered)
            {
                if (_players.TryGetValue(p.Id, out PlayerView old)) old.Destroy();
                _players[p.Id] = new PlayerView(_root, _pets, p, _map.layout, Options, _unit);
            }
            foreach (PlayerMove m in _moved)
                if (_players.TryGetValue(m.Id, out PlayerView v)) v.Push(m);
            foreach (PlayerView v in _players.Values) v.Update(nowMs);
        }
    }
}
