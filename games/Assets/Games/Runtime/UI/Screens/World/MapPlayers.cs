using System.Collections.Generic;
using Games.Core.Art;
using Games.Core.Auth;
using Games.Core.Common;
using Games.Core.Map;
using Games.Core.Pet;
using Games.Core.Players;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    sealed class PlayerView
    {
        readonly RectTransform _stage, _petParent, _petFront;
        readonly CharacterRig _rig;
        PlayerTrack _track;
        readonly float _unit;
        PetView _pet;
        int _state = -1, _level;
        bool _facingRight, _wings;
        WingBob _bob = new WingBob();
        CharacterLook _look;
        Vector2 _prev, _cur;
        /// <summary>Màu tên theo sứ quân (chiến trường Tranh Bá); null hay trả null là màu thường.</summary>
        readonly System.Func<ClanTag, uint?> _nameColor;
        CharacterLabel _label;

        /// <param name="nameColor">màu tên theo sứ quân của người này (chiến trường Tranh Bá); null: màu thường.</param>
        public PlayerView(RectTransform parent, RectTransform petParent, MapPlayer p, MapLayout layout, CharacterOptionSet options, float unit, System.Func<long> ticks = null,
            RectTransform petFront = null, System.Func<ClanTag, uint?> nameColor = null)
        {
            Id = p.Id;
            _nameColor = nameColor;
            _unit = unit;
            _petParent = petParent;
            _petFront = petFront;
            _stage = UiKit.Node("Player " + p.Id, parent);
            _stage.anchorMin = _stage.anchorMax = new Vector2(0, 1);
            _stage.sizeDelta = Vector2.zero;
            CharacterSheets sheets = CharacterSheets.Load();
            if (sheets != null)
            {
                _rig = new CharacterRig(_stage, sheets, MapViewSpec.PictureScale * unit) { FacingRight = p.FacingRight, TickSource = ticks };
                _rig.SetAnchor(MapViewSpec.Anchor.Left, MapViewSpec.Anchor.Right);
            }
            PutAt(p.X, p.Y, p.State, p.FacingRight);
            Dress(p.Look, options);
            Pose(p.State, p.FacingRight);
            ShowPet(p.Id, layout);
            _level = Look.level;
        }

        public CharacterRecord Look { get; private set; }

        /// <summary>Đứng ngay ở chỗ server báo (góc trái, đỉnh, đơn vị server), bỏ đường đi đang chạy: không đi từ chỗ cũ tới.</summary>
        void PutAt(int x, int y, int state, bool facingRight)
        {
            PlayerMove first = PlayerTrack.ToClient(new PlayerMove { Id = Id, X = x, Y = y, State = state, FacingRight = facingRight, TimeMs = long.MinValue / 2 });
            _track = new PlayerTrack();
            _track.Push(first);
            Feet = _prev = _cur = new Vector2(MapPlayer.FeetX(first.X), MapPlayer.FeetY(first.Y));
            Place(_cur.x, _cur.y);
        }

        /// <summary>Dáng theo <paramref name="state"/> như người vừa dựng: bỏ dáng và số đếm rời thang của lần trước.</summary>
        void Repose(int state, bool facingRight)
        {
            _state = -1;
            _leaveTicks = 0;
            _lastSampled = -1;
            Pose(state, facingRight);
        }

        /// <summary>Màn bản đồ hiện lại sau trận của mình: người này đã đi trong lúc bản đồ khuất thì đứng ngay ở chỗ mới, như người vừa dựng.</summary>
        public void Snap(PlayerMove m)
        {
            PutAt(m.X, m.Y, m.State, m.FacingRight);
            Repose(m.State, m.FacingRight);
        }

        /// <summary>Người này vào trận: ẩn hình và thú cưng (không huỷ), <see cref="Return"/> hiện lại khi hết trận.</summary>
        public void Hide()
        {
            _stage.gameObject.SetActive(false);
            _pet?.Root.gameObject.SetActive(false);
        }

        /// <summary>
        /// Hết trận: hiện lại hình đã ẩn (<see cref="Hide"/>) ở chỗ và dáng server báo, như người vừa vào bản đồ. Đồ, tên, thẻ sứ quân
        /// đổi trong lúc đánh thì mặc lại; thú cưng đổi thì dựng thú mới, không thì thú cũ hiện lại và tự theo chủ.
        /// </summary>
        public void Return(MapPlayer p, MapLayout layout, CharacterOptionSet options)
        {
            _stage.gameObject.SetActive(true);
            _bob = new WingBob();
            PutAt(p.X, p.Y, p.State, p.FacingRight);
            int pet = Look.pet;
            if (SameDress(Look, p.Look))
            {
                Look = p.Look;
                Retint(); // sứ quân của mình có thể đổi lúc hình này ẩn
            }
            else Dress(p.Look, options);
            Repose(p.State, p.FacingRight);
            if (Look.pet != pet) ShowPet(p.Id, layout);
            else _pet?.Root.gameObject.SetActive(true);
            _level = Look.level;
        }

        /// <summary>Hai bản ghi vẽ ra cùng một hình, tên và thẻ: khỏi mặc lại (<see cref="Dress"/>).</summary>
        static bool SameDress(CharacterRecord a, CharacterRecord b)
        {
            if (a == null || b == null) return false;
            Appearance x = a.appearance, y = b.appearance;
            return a.name == b.name && RemotePlayerFeed.SameLook(a, b) && Games.Core.Clan.RemoteClan.SameTag(a.clan, b.clan)
                && (x.gender, x.face, x.hair, x.skin, x.hairTint, x.element) == (y.gender, y.face, y.hair, y.skin, y.hairTint, y.element);
        }

        public void Restyle(MapPlayer p, MapLayout layout, CharacterOptionSet options)
        {
            int pet = Look.pet;
            Dress(p.Look, options);
            if (Look.pet == pet) return;
            ShowPet(p.Id, layout);
            _pet?.Cue(PetSpec.Cue.Summon);
        }

        void Dress(CharacterRecord look, CharacterOptionSet options)
        {
            Look = look = look ?? new CharacterRecord();
            _wings = look.wing != WingSpec.None;
            if (_rig == null) return;
            CharacterLook l = _look = CharacterRig.Look(look, options);
            _rig.Show(l, options.Get(CharacterOptionSet.HairColor, look.appearance.hairTint), options.Get(CharacterOptionSet.Skin, look.appearance.skin), HudPrefs.OtherWeaponFx);
            _label = _rig.ShowLabel(look.name, false, look.clan, look.title, Id);
            Retint();
        }

        /// <summary>Tô lại tên theo sứ quân (sứ quân của mình hay bản đồ vừa đổi).</summary>
        public void Retint() => _label?.SetNameColor(_nameColor?.Invoke(Look?.clan));

        /// <summary>Nhãn tên trên đầu (test).</summary>
        internal CharacterLabel Label => _label;

        void ShowPet(int id, MapLayout layout)
        {
            _pet?.Destroy();
            _pet = null;
            if (!PetSpec.Valid(Look.pet)) return;
            _pet = new PetView(_petParent, Look.pet, _unit, id);
            _pet.MapExtras(_petFront);
            _pet.Spawn(Owner(), layout);
        }

        public int Id { get; }
        public CharacterRig Rig => _rig;
        public RectTransform Stage => _stage;
        public PetView Pet => _pet;
        public Vector2 Feet { get; private set; }

        public PetOwner Owner() => MapPlayerLayer.Owner(Feet, _state < 0 ? 0 : _state, _facingRight, _wings);

        public void Push(PlayerMove m) => _track.Push(PlayerTrack.ToClient(m));

        public Vector2 Drawn { get; private set; }

        public void Tick(long nowMs)
        {
            PlayerPose pose = _track.Sample(nowMs);
            _prev = _cur;
            _cur = new Vector2(MapPlayer.FeetX(pose.X), MapPlayer.FeetY(pose.Y));
            Feet = _cur;
            int shown = PlayerTrack.Shown(pose.State, ref _leaveTicks, _lastSampled);
            _lastSampled = pose.State;
            int was = _state;
            Pose(shown, pose.FacingRight);
            _bob.Tick(_wings, (MoveState)shown);
            PetCues(was);
        }

        // docs/app/character-sprites.md#thú-cưng-làm-lại-thêm: what the client learns about another player (a slash, a higher
        // level in Players) reaches their pet.
        void PetCues(int was)
        {
            if (_state == PlayerTrackSpec.Slash && was != PlayerTrackSpec.Slash) _pet?.Model?.LungeAhead();
            if (_level > 0 && Look.level > _level) _pet?.Cue(PetSpec.Cue.LevelUp);
            _level = Look.level;
        }

        int _leaveTicks, _lastSampled = -1;

        public void Draw(float alpha, bool othersFx)
        {
            Place(SmoothedX(_prev.x, _cur.x, alpha), Smoothed(_prev.y, _cur.y, alpha));
            WeaponFx(othersFx);
        }

        public static float Smoothed(float previous, float current, float alpha) =>
            current + PetSmoothing.Offset(Mathf.RoundToInt(previous), Mathf.RoundToInt(current), alpha, PetSpec.Smooth.Limit);

        public static float SmoothedX(float previousFeet, float currentFeet, float alpha) =>
            currentFeet + PetSmoothing.Offset(Mathf.RoundToInt(previousFeet - PhysicsSpec.Width / 2), Mathf.RoundToInt(currentFeet - PhysicsSpec.Width / 2), alpha, PetSpec.Smooth.Limit);

        public void WeaponFx(bool othersOn)
        {
            if (_rig == null) return;
            int code = _look.FxCode(othersOn);
            if (code != _rig.WeaponFxCode) _rig.SetWeaponFx(code);
        }

        void Place(float feetX, float feetY)
        {
            Drawn = new Vector2(feetX, feetY);
            // docs/app/character-sprites.md#nhún-khi-có-cánh
            _stage.anchoredPosition = new Vector2(feetX, -(feetY + _bob.Offset)) * _unit;
        }

        void Pose(int state, bool right)
        {
            _facingRight = right;
            if (_rig == null) { _state = state; return; }
            _rig.FacingRight = right;
            if (state == _state) return;
            _state = state;
            MapView.AnchorRig(_rig, state);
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
        RectTransform _petsFront;
        readonly MapData _map;
        readonly IPlayerFeed _feed;
        readonly IPlayerAway _away;
        readonly float _unit;
        readonly Dictionary<int, PlayerView> _players = new Dictionary<int, PlayerView>();
        /// <summary>Hình của người đang trong trận (<see cref="IPlayerAway"/>): ẩn, không tick, không vẽ, không chọn được; hết trận thì về
        /// <see cref="_players"/>, rời khu thì huỷ. Nằm dưới cùng nút với người đang hiện nên bị huỷ cùng bản đồ.</summary>
        readonly Dictionary<int, PlayerView> _hidden = new Dictionary<int, PlayerView>();
        readonly List<int> _gone = new List<int>();
        bool _snap;
        readonly List<MapPlayer> _entered = new List<MapPlayer>();
        readonly List<PlayerMove> _moved = new List<PlayerMove>();
        readonly List<int> _left = new List<int>();
        PetView _heroPet;
        Vector2 _heroFeet;
        int _heroState;
        bool _heroRight = true, _heroWings, _heroDriven;
        float _heroAlpha = 1;
        long _petTick = long.MinValue, _playerTick = long.MinValue, _ticks;

        public MapPlayerLayer(RectTransform world, MapData map, IPlayerFeed feed, float unit)
        {
            _map = map;
            _feed = feed;
            _away = feed as IPlayerAway;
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

        /// <summary>Màu tên người khác theo sứ quân của họ (chiến trường Tranh Bá, <see cref="MapView"/> đặt); null là màu thường.</summary>
        public System.Func<ClanTag, uint?> NameColor;

        /// <summary>Tô lại tên mọi người (sứ quân của mình vừa đổi).</summary>
        public void Retint()
        {
            foreach (PlayerView v in _players.Values) v.Retint();
        }

        /// <summary>Layer above the characters for the near half of a flying pet's play loop (remake-only).</summary>
        public void PetsInFront(RectTransform front) => _petsFront = front;

        /// <summary>Remake-only event emote for the pet of <paramref name="player"/> (<see cref="MapView.HeroSpeaker"/>: own pet).</summary>
        public void Cue(int player, string cue)
        {
            if (player == MapView.HeroSpeaker) _heroPet?.Cue(cue);
            else if (_players.TryGetValue(player, out PlayerView v)) v.Pet?.Cue(cue);
        }
        public IReadOnlyDictionary<int, PlayerView> Players => _players;

        /// <summary>Hình đang ẩn của người trong trận, theo mã nhân vật (test).</summary>
        internal IReadOnlyDictionary<int, PlayerView> Hidden => _hidden;

        /// <summary>Người <c>id</c> vừa bị ẩn vì vào trận (<see cref="MapView"/> bỏ bóng chat của họ).</summary>
        public System.Action<int> Hid;

        public PetView HeroPet => _heroPet;
        public long Ticks => _ticks;

        public void StepPlayers(int ticks, long nowMs)
        {
            for (int i = 0; i < ticks; i++)
            {
                _ticks++;
                foreach (PlayerView v in _players.Values) v.Tick(nowMs);
            }
            foreach (PlayerView v in _players.Values) v.Draw(1, HudPrefs.OtherWeaponFx);
        }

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
            _heroWings = wings;
            SetHero(feet, _heroState, facingRight);
            // sqlp.h(I) keeps the pet when the id is the same (docs/app/character-sprites.md#thú-cưng-trên-bản-đồ).
            if (_heroPet != null && _heroPet.PetId == petId) return;
            _heroPet?.Destroy();
            _heroPet = null;
            if (!PetSpec.Valid(petId)) return;
            _heroPet = new PetView(_pets, petId, _unit, ownerId);
            _heroPet.MapExtras(_petsFront);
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
            long tick = GameTicker.LogicTick;
            if (_petTick == long.MinValue || tick < _petTick) _petTick = tick;
            int n = (int)System.Math.Min(tick - _petTick, MapViewSpec.PetCatchUpTicks);
            _petTick = tick;
            for (int i = 0; i < n; i++)
            {
                if (!_heroDriven) _heroPet?.Step(HeroOwner(), _map.layout);
                foreach (PlayerView v in _players.Values) v.Pet?.Step(v.Owner(), _map.layout);
            }
            float others = GameTicker.LogicAlpha;
            RenderPets(_heroDriven ? _heroAlpha : others, others);
        }

        /// <summary>Người đang ẩn mà không còn trong trận ở khu này (rời khu, đổi bản đồ lúc đang đánh): huỷ hình. Người hết trận đã về
        /// <see cref="_players"/> ở trên nên không còn trong <see cref="_hidden"/>.</summary>
        void DropGone()
        {
            if (_hidden.Count == 0) return;
            _gone.Clear();
            foreach (int id in _hidden.Keys)
                if (!_away.Away(id)) _gone.Add(id);
            foreach (int id in _gone)
            {
                _hidden[id].Destroy();
                _hidden.Remove(id);
            }
        }

        /// <summary>
        /// Màn bản đồ hiện lại sau trận của mình (<see cref="MapView.Resume"/>): lần <see cref="Update"/> kế tiếp so lại với nguồn như mọi
        /// lần (người rời thì bỏ, người vào thì dựng), riêng người đã đi trong lúc khuất thì đứng ngay ở chỗ mới; các tick trôi qua lúc
        /// khuất không chạy bù.
        /// </summary>
        public void Resume()
        {
            _snap = true;
            _petTick = _playerTick = long.MinValue;
            _heroDriven = false;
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
                    _players.Remove(id);
                    if (_away != null && _away.Away(id))
                    {
                        v.Hide();
                        _hidden[id] = v;
                        Hid?.Invoke(id);
                    }
                    else v.Destroy();
                }
            foreach (MapPlayer p in _entered)
            {
                if (_players.TryGetValue(p.Id, out PlayerView old)) old.Restyle(p, _map.layout, Options);
                else if (_hidden.TryGetValue(p.Id, out PlayerView back))
                {
                    _hidden.Remove(p.Id);
                    back.Return(p, _map.layout, Options);
                    _players[p.Id] = back;
                }
                else _players[p.Id] = new PlayerView(_root, _pets, p, _map.layout, Options, _unit, () => _ticks, _petsFront, c => NameColor?.Invoke(c));
            }
            DropGone();
            bool snap = _snap;
            _snap = false;
            foreach (PlayerMove m in _moved)
                if (_players.TryGetValue(m.Id, out PlayerView v))
                {
                    if (snap) v.Snap(m);
                    else v.Push(m);
                }
            long tick = GameTicker.LogicTick;
            if (_playerTick == long.MinValue || tick < _playerTick) _playerTick = tick;
            int n = (int)System.Math.Min(tick - _playerTick, PhysicsSpec.MaxTicksPerFrame);
            _playerTick = tick;
            for (int i = 0; i < n; i++)
            {
                _ticks++;
                foreach (PlayerView v in _players.Values) v.Tick(nowMs);
            }
            bool othersFx = HudPrefs.OtherWeaponFx;
            float alpha = GameTicker.LogicAlpha;
            foreach (PlayerView v in _players.Values) v.Draw(alpha, othersFx);
            TickPets();
        }
    }
}
