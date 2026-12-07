using System.Collections.Generic;
using Games.Core.Art;
using Games.Core.Pet;

namespace Games.UI.Screens
{
    // docs/app/character-sprites.md#thú-cưng-làm-lại-thêm — remake-only: own pet greets a new pet / level (not in 1.1.2).
    public sealed partial class WorldScreen
    {
        readonly PetWatch _petWatch = new PetWatch();
        readonly List<string> _petCues = new List<string>();

        void CueHeroPet()
        {
            Games.Core.Common.CharacterRecord me = App != null ? App.Character : null;
            if (_view == null || me == null) return;
            // The new pet is not on the map yet (its view is built on the next ShowHero): wait so its summon is not lost.
            if (PetSpec.Valid(me.pet) && (_view.Players.HeroPet == null || _view.Players.HeroPet.PetId != me.pet)) return;
            _petCues.Clear();
            _petWatch.See(me.name, me.level, me.pet, _petCues);
            foreach (string cue in _petCues) _view.Players.Cue(MapView.HeroSpeaker, cue);
        }
    }
}
