using Games.Core.Art;
using Games.Core.Map;
using Games.Core.Pet;

namespace Games.UI.Screens
{
    // docs/app/character-sprites.md#thú-cưng-làm-lại-thêm — remake-only pet reactions on the map (not in 1.1.2).
    sealed partial class MapView
    {
        /// <summary>The hero slashed: the pet dashes at the targeted mob when it is near, else ahead of the hero.</summary>
        void PetJoinsSlash()
        {
            Pet pet = Players?.HeroPet?.Model;
            if (pet == null || Body == null) return;
            if (MobShown(Target))
            {
                MobWalker w = Entities.Mobs[Target].Walker;
                int x = w.X + w.Width / 2, y = w.Y + w.Height / 2;
                if (System.Math.Abs(x - Body.X) <= PetSpec.Lunge.Seek)
                {
                    pet.Lunge(x, y);
                    return;
                }
            }
            pet.LungeAhead();
        }

        /// <summary>A chat bubble went up over <paramref name="player"/>: their pet may answer with its chat emote.</summary>
        void PetHearsChat(int player) => Players?.Cue(player, PetSpec.Cue.Chat);
    }
}
