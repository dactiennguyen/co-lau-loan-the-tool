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
    sealed class PlayerView
    {
        readonly RectTransform _stage;
        readonly CharacterRig _rig;
        readonly PetView _pet;
        readonly PlayerTrack _track = new PlayerTrack();
        readonly float _unit;
        int _state = -1;
        bool _facingRight, _wings;
        CharacterLook _look;

        public PlayerView(RectTransform parent, RectTransform petParent, MapPlayer p, MapLayout layout, CharacterOptionSet options, float unit)
        {
            Id = p.Id;
            _unit = unit;
            _stage = UiKit.Node("Player " + p.Id, parent);
            _stage.anchorMin = _stage.anchorMax = new Vector2(0, 1);
            _stage.sizeDelta = Vector2.zero;
            CharacterSheets sheets = CharacterSheets.Load();
            CharacterRecord look = p.Look ?? new CharacterRecord();
            _wings = look.wing != 0;
            if (sheets != null)
            {
                _rig = new CharacterRig(_stage, sheets, MapViewSpec.PictureScale * unit) { FacingRight = p.FacingRight };
                _rig.SetAnchor(MapViewSpec.Anchor.Left, MapViewSpec.Anchor.Right);
                CharacterLook l = _look = CharacterRig.Look(look, options);
                _rig.Show(l, options.Get(CharacterOptionSet.HairColor, look.appearance.hairTint), options.Get(CharacterOptionSet.Skin, look.appearance.skin), HudPrefs.OtherWeaponFx);
                _rig.ShowLabel(look.name, false, look.clan);
            }
            _track.Push(new PlayerMove { Id = p.Id, X = p.X, Y = p.Y, State = p.State, FacingRight = p.FacingRight, TimeMs = long.MinValue / 2 });
            float feetX = MapPlayer.FeetX(p.X), feetY = MapPlayer.FeetY(p.Y);
            Place(feetX, feetY);
            Pose(p.State, p.FacingRight);
            if (PetSpec.Valid(look.pet))
            {
                _pet = new PetView(petParent, look.pet, unit, p.Id);
                _pet.Spawn(Owner(), layout);
            }
        }

        public int Id { get; }
        public CharacterRig Rig => _rig;
        public PetView Pet => _pet;
        public Vector2 Feet { get; private set; }

        public PetOwner Owner() => MapPlayerLayer.Owner(Feet, _state < 0 ? 0 : _state, _facingRight, _wings);

        public void Push(PlayerMove m) => _track.Push(m);

        public void Update(long nowMs, bool othersFx)
        {
            PlayerPose pose = _track.Sample(nowMs);
            Place(MapPlayer.FeetX(pose.X), MapPlayer.FeetY(pose.Y));
            Pose(pose.State, pose.FacingRight);
            WeaponFx(othersFx);
        }

        public void WeaponFx(bool othersOn)
        {
            if (_rig == null) return;
            int code = _look.FxCode(othersOn);
            if (code != _rig.WeaponFxCode) _rig.SetWeaponFx(code);
        }

        void Place(float feetX, float feetY)
        {
            Feet = new Vector2(feetX, feetY);
            _stage.anchoredPosition = new Vector2(feetX, -feetY) * _unit;
        }

        void Pose(int state, bool right)
        {
            _facingRight = right;
            if (_rig == null) { _state = state; return; }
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
        Vector2 _heroFeet;
        int _heroState;
        bool _heroRight = true, _heroWings, _heroDriven;
        float _heroAlpha = 1;
        long _petTick = long.MinValue;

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

        public static PetOwner Owner(Vector2 feet, int state, bool facingRight, bool wings)
        {
            (int height, int width) = PetSpec.Stage(Screen.width, Screen.height);
            return Pet.Owner(feet.x, feet.y, state, facingRight, wings, height, width);
        }

        PetOwner HeroOwner() => Owner(_heroFeet, _heroState, _heroRight, _heroWings);

        public void SetHero(Vector2 feet, int state, bool facingRight, float alpha = 1)
        {
            _heroFeet = feet;
            _heroState = state;
            _heroRight = facingRight;
            _heroAlpha = alpha;
        }

        public void HeroStepped(Vector2 feet, int state, bool facingRight)
        {
            _heroDriven = true;
            SetHero(feet, state, facingRight, 0);
            _heroPet?.Step(HeroOwner(), _map.layout);
        }

        public void ShowHeroPet(int petId, Vector2 feet, bool facingRight, bool wings, long ownerId = 0)
        {
            _heroPet?.Destroy();
            _heroPet = null;
            _heroWings = wings;
            SetHero(feet, _heroState, facingRight);
            if (!PetSpec.Valid(petId)) return;
            _heroPet = new PetView(_pets, petId, _unit, ownerId);
            _heroPet.Spawn(HeroOwner(), _map.layout);
        }

        public void StepPets(int ticks)
        {
            for (int i = 0; i < ticks; i++)
            {
                _heroPet?.Step(HeroOwner(), _map.layout);
                foreach (PlayerView v in _players.Values) v.Pet?.Step(v.Owner(), _map.layout);
            }
            RenderPets(1, 1);
        }

        void RenderPets(float heroAlpha, float othersAlpha)
        {
            _heroPet?.Render(heroAlpha);
            foreach (PlayerView v in _players.Values) v.Pet?.Render(othersAlpha);
        }

        void TickPets()
        {
            float exact = GameClock.Time / PhysicsSpec.Tick;
            long tick = GameTicker.TickAt(GameClock.Time);
            if (_petTick == long.MinValue || tick < _petTick) _petTick = tick;
            int n = (int)System.Math.Min(tick - _petTick, MapViewSpec.PetCatchUpTicks);
            _petTick = tick;
            for (int i = 0; i < n; i++)
            {
                if (!_heroDriven) _heroPet?.Step(HeroOwner(), _map.layout);
                foreach (PlayerView v in _players.Values) v.Pet?.Step(v.Owner(), _map.layout);
            }
            float others = exact - tick;
            RenderPets(_heroDriven ? _heroAlpha : others, others);
        }

        public void Update(long nowMs)
        {
            if (_feed == null)
            {
                TickPets();
                return;
            }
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
            bool othersFx = HudPrefs.OtherWeaponFx;
            foreach (PlayerView v in _players.Values) v.Update(nowMs, othersFx);
            TickPets();
        }
    }
}
