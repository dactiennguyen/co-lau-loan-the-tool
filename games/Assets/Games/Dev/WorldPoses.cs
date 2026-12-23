using System.Collections.Generic;
using Games.Core.Art;
using Games.Core.Map;
using Games.UI;
using Games.UI.Screens;
using UnityEngine;

namespace Games.Dev
{
    public static class WorldPoses
    {
        public static bool Attack(WorldScreen screen, int ticks)
        {
            MapView view = screen.View;
            if (view == null) return false;
            PlatformBody body = view.Body;
            if (body == null || !body.StartAttack()) return false;
            for (int i = 0; i < System.Math.Min(ticks, MapAttack.Ticks - 1); i++) body.Step(0, false);
            view.ShowAttackPose();
            return true;
        }

        public static MoveState Jump(WorldScreen screen, int ticks)
        {
            MapView view = screen.View;
            if (view == null) return MoveState.Stand;
            screen.Unfollow();
            PlatformBody body = view.Body;
            if (body == null) return MoveState.Stand;
            body.Step(0, 0, true);
            for (int i = 0; i < ticks; i++) body.Step(0, false);
            view.Feet = new Vector2(body.X, body.Y);
            CharacterRig hero = view.Hero;
            if (hero == null) return body.State;
            hero.FacingRight = body.FacingRight;
            int Pick(IReadOnlyList<int> table) => table[System.Math.Min(System.Math.Max(body.StateTicks, 0), table.Count - 1)];
            switch (body.State)
            {
                case MoveState.Jump: hero.Play(MotionSpec.JumpMotion, CharacterMotion.Single(Pick(MotionSpec.JumpUp)), false); break;
                case MoveState.Fall: hero.Play(MotionSpec.FallMotion, CharacterMotion.Single(Pick(MotionSpec.FallDown)), false); break;
                case MoveState.Land: hero.Play(MotionSpec.FallMotion, MotionSpec.Landing, false); break;
            }
            view.Layout();
            return body.State;
        }

        public static void Run(WorldScreen screen, bool facingRight)
        {
            MapView view = screen.View;
            CharacterRig hero = view?.Hero;
            if (hero == null) return;
            screen.Unfollow();
            hero.FacingRight = facingRight;
            hero.Play(MotionSpec.RunMotion, MotionSpec.RunSteps);
            view.Layout();
        }

        public static void Climb(WorldScreen screen, int step)
        {
            MapView view = screen.View;
            if (view?.Hero == null) return;
            screen.Unfollow();
            view.Hero.Play(MotionSpec.LadderMotion, CharacterMotion.Single(step), false);
            view.Layout();
        }

        public static int PetFollow(WorldScreen screen, int ticks, int dir)
        {
            MapView view = screen.View;
            PlatformBody body = view?.Body;
            if (body == null || view.Players == null) return 0;
            screen.Unfollow();
            for (int i = 0; i < ticks; i++) body.Step(dir, false);
            view.Feet = new Vector2(body.X, body.Y);
            CharacterRig hero = view.Hero;
            if (hero != null)
            {
                hero.FacingRight = body.FacingRight;
                if (body.State == MoveState.Run) hero.Play(MotionSpec.RunMotion, MotionSpec.RunSteps);
                else hero.Play(Games.UI.Specs.CharacterRigSpec.Stand, MotionSpec.Stand);
            }
            view.Follow();
            return ticks;
        }

        public static MoveState PetJump(WorldScreen screen, int frames, float frameSeconds)
        {
            MapView view = screen.View;
            PlatformBody body = view?.Body;
            if (body == null) return MoveState.Stand;
            screen.Unfollow();
            for (int f = 0; f < frames; f++) body.Update(frameSeconds, 0, 0, f == 0);
            view.Feet = new Vector2(body.X, body.Y);
            CharacterRig hero = view.Hero;
            if (hero != null)
            {
                int Pick(IReadOnlyList<int> table) => table[System.Math.Min(System.Math.Max(body.StateTicks, 0), table.Count - 1)];
                switch (body.State)
                {
                    case MoveState.Jump: hero.Play(MotionSpec.JumpMotion, CharacterMotion.Single(Pick(MotionSpec.JumpUp)), false); break;
                    case MoveState.Fall: hero.Play(MotionSpec.FallMotion, CharacterMotion.Single(Pick(MotionSpec.FallDown)), false); break;
                    case MoveState.Land: hero.Play(MotionSpec.FallMotion, MotionSpec.Landing, false); break;
                    default: hero.Play(Games.UI.Specs.CharacterRigSpec.Stand, MotionSpec.Stand); break;
                }
            }
            view.Layout();
            return body.State;
        }

        public static int PetUntil(WorldScreen screen, int mode, int maxTicks, int after)
        {
            MapView view = screen.View;
            PetView pet = view?.Players?.HeroPet;
            if (pet?.Model == null) return -1;
            int t = 0;
            while (t < maxTicks && pet.Model.Animator.Mode != mode)
            {
                view.Players.StepPets(1);
                t++;
            }
            if (pet.Model.Animator.Mode == mode) view.Players.StepPets(after);
            view.Layout();
            return pet.Model.Animator.Mode == mode ? t : -1;
        }

        public static void SetPlayers(int count, int titles = 0, bool costumes = false, bool clans = false)
        {
            MockPlayers.Count = count;
            MockPlayers.Titles = titles;
            MockPlayers.Costumes = costumes;
            MockPlayers.Clans = clans;
        }

        public static int PlayerCount(WorldScreen screen) => screen.View?.Players?.Players.Count ?? 0;

        public static int SwitchTarget(WorldScreen screen) => screen.View != null ? screen.View.SwitchTarget() : -1;

        /// <summary>Chạm người chơi giả thứ <paramref name="index"/> (<see cref="MockPlayers"/>) trên bản đồ, chọn làm mục tiêu; trả
        /// người đó trong danh sách, null khi không có.</summary>
        public static Games.Core.Players.MapPlayer SelectMockPlayer(WorldScreen screen, int index)
        {
            int id = MockPlayersSpec.FirstId + index;
            Games.Core.Players.MapPlayer p = screen.View?.Roster?.Find(id);
            if (p != null) screen.View.SelectPlayer(id);
            return p;
        }
    }
}
