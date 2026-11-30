using System.Collections.Generic;
using Games.Core.Battle;
using Games.Core.Specs;
using UnityEngine;
using F = Games.UI.Screens.SkillEffect.Family;
using K = Games.Core.Specs.BattleSkillSpec;

namespace Games.UI.Screens
{
    sealed class SkillCaster
    {
        readonly RectTransform _layer;
        readonly BattleStage _stage;
        readonly System.Random _rng;
        readonly List<SkillEffect> _live = new List<SkillEffect>();

        public SkillCaster(Transform parent, BattleStage stage, System.Random rng)
        {
            _layer = Bu.Node(parent, "Skills");
            _stage = stage;
            _rng = rng;
        }

        public bool Busy => _live.Count > 0;

        SkillEffect Make(int code, F family, float scale, float px, float py)
        {
            int burst = code == 4005 ? 2 : 0;
            var e = new SkillEffect(_layer, code, family, scale, px, py,
                (x, y, d) => _stage.Effects.Explode(BattleBoardSpec.Fire.Sheets[burst], x, y, d));
            _live.Add(e);
            return e;
        }

        public void Cast(MoveResult r)
        {
            int user = r.Side, t = 1 - user;
            (float bx, float by, float bw, float bh) = _stage.Fighter(t).Box;
            (float ux, float uy, float uw, float uh) = _stage.Fighter(user).Box;
            float tx = bx + bw / 2, ty = by + bh / 2, foot = by + bh;
            float w24 = user == 0 ? K.Diagonal : -K.Diagonal;
            float zoom = _stage.Board.Zoom;
            int code = r.Skill;
            switch (code)
            {
                case 1000:
                case 4000:
                case 4008:
                case 2003:
                    Make(code == 4008 ? 4000 : code, F.Projectile, 1, tx, ty).Projectile(tx - w24, ty - K.Diagonal, tx, ty, K.FirstDelay);
                    if (code != 2003)
                        foreach (int cell in r.Cells)
                        {
                            (float x, float y) = _stage.Board.CellCenter(cell);
                            int extra = _rng.Next(code == 4008 ? K.MeteorDelayRandom : K.CellDelayRandom);
                            Make(code == 4008 ? 4000 : code, F.Projectile, zoom, x, y).Projectile(x - w24, y - K.Diagonal, x, y, K.FirstDelay + extra);
                        }
                    Sparks(t);
                    break;
                case 1006:
                    Make(code, F.Projectile, 1, tx, foot).Projectile(tx - w24, foot - K.Diagonal, tx, foot, K.FirstDelay);
                    foreach (int cell in r.Cells)
                    {
                        (float x, float y) = _stage.Board.CellCenter(cell);
                        Make(code, F.Projectile, zoom, x, y).Projectile(x - w24, y - K.Diagonal, x, y, _rng.Next(K.ColumnDelayRandom) + K.ColumnDelayBase);
                    }
                    Sparks(t);
                    break;
                case 4006:
                    Make(code, F.Projectile, 1, tx, ty).Projectile(tx, ty - K.Diagonal, tx, ty, 0);
                    foreach (int cell in r.Cells)
                    {
                        (float x, float y) = _stage.Board.CellCenter(cell);
                        Make(code, F.Projectile, zoom, x, y).Projectile(x, y - K.Diagonal, x, y, _rng.Next(K.SnowDelayRandom) + K.SnowDelayBase);
                    }
                    Sparks(t);
                    break;
                case 1001:
                    foreach (int cell in r.Cells)
                    {
                        (float x, float y) = _stage.Board.CellCenter(cell);
                        Make(code, F.Ring, zoom, x, y).At(x, y, K.Open.FireDelay, false, K.AnchorCenter);
                    }
                    break;
                case 1007:
                    Make(code, F.Drop, 1, tx, foot).At(tx, foot, K.FirstDelay);
                    foreach (int cell in r.Cells)
                    {
                        (float x, float y) = _stage.Board.CellCenter(cell);
                        Make(code, F.Drop, zoom, x, y).At(x, y, _rng.Next(K.ColumnDelayRandom) + K.LavaDelayBase);
                    }
                    Sparks(t);
                    break;
                case 4007:
                    foreach (int cell in r.Cells)
                    {
                        (float x, float y) = _stage.Board.CellCenter(cell);
                        Make(code, F.Drop, zoom, x, y).At(x, y, _rng.Next(K.SnowDelayRandom) + K.SnowDelayBase);
                    }
                    break;
                case 4001:
                {
                    float cx = ux + uw / 2, cy = uy + uh - K.HealRaise;
                    Make(code, F.Still, 1, cx, cy).At(cx, cy, K.FirstDelay, false, K.AnchorBottomCenter);
                    break;
                }
                case 4003:
                    Make(code, F.Still, 1, tx, foot).At(tx, foot, 0, tx < _stage.Width / 2f, K.AnchorBottomCenter);
                    Sparks(t);
                    break;
                case 1004:
                {
                    bool left = tx < _stage.Width / 2f;
                    float px = left ? tx - K.LionOffset : tx + K.LionOffset;
                    Make(code, F.Lion, 1, px, foot).At(px, foot, 0, left, left ? K.AnchorBottomLeft : K.AnchorBottomRight);
                    Sparks(t);
                    break;
                }
                case 1005:
                case 4005:
                {
                    float cx = ux + uw / 2;
                    float sx = Mathf.Round(tx + (cx - tx) / K.Open.BetweenFactor), sy = Mathf.Round(ty + (uy + uh / 2 - ty) / K.Open.BetweenFactor);
                    Make(code, F.Palm, 1, tx, ty).Palm(sx, sy, tx, K.PalmDelay);
                    Sparks(t);
                    break;
                }
            }
        }

        void Sparks(int side)
        {
            (float x, float y, float w, float h) = _stage.Fighter(side).Box;
            float cx = x + w / 2, cy = y + h / 2;
            for (int i = 0; i < K.Hit.MaxSparks; i++)
                _stage.Effects.Spark(K.Hit.Sheet, K.Hit.Action, cx + _rng.Next(K.Hit.SpreadX) - K.Hit.SpreadX / 2f,
                    cy + (_rng.Next(2 * K.Hit.SpreadY) - K.Hit.SpreadY) / 2f, _rng.Next(K.Hit.DelayRandom));
        }

        public void Step()
        {
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                _live[i].Step();
                if (_live[i].Running) continue;
                _live[i].Destroy();
                _live.RemoveAt(i);
            }
        }

        public void Present()
        {
            foreach (SkillEffect e in _live) e.Present();
        }
    }
}
