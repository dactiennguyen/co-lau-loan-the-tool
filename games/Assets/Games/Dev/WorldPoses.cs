using Games.Core.Art;
using Games.Core.Specs;
using Games.Core.World;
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
            int Pick(int[] table) => table[System.Math.Min(System.Math.Max(body.StateTicks, 0), table.Length - 1)];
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

        public static void SetPlayers(int count) => MockPlayers.Count = count;

        public static int PlayerCount(WorldScreen screen) => screen.View?.Players?.Players.Count ?? 0;

        public static int SwitchTarget(WorldScreen screen) => screen.View != null ? screen.View.SwitchTarget() : -1;
    }
}
