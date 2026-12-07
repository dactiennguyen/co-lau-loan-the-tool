using System.Collections.Generic;
using Games.Core.Art;

namespace Games.Core.Pet
{
    /// <summary>
    /// Remake-only (docs/app/character-sprites.md#thú-cưng-làm-lại-thêm): turns what the client learns about a character
    /// (name, level, worn pet) into pet cues. First sight of a character with a pet and a newly worn pet give
    /// <see cref="PetSpec.Cue.Summon"/>; a higher level than last seen gives <see cref="PetSpec.Cue.LevelUp"/>.
    /// </summary>
    public sealed class PetWatch
    {
        string? _name;
        int _level, _pet;

        public void See(string? name, int level, int pet, List<string> cues)
        {
            if (name != _name)
            {
                _name = name;
                _level = level;
                _pet = pet;
                if (PetSpec.Valid(pet)) cues.Add(PetSpec.Cue.Summon);
                return;
            }
            if (pet != _pet)
            {
                _pet = pet;
                if (PetSpec.Valid(pet)) cues.Add(PetSpec.Cue.Summon);
            }
            if (_level > 0 && level > _level) cues.Add(PetSpec.Cue.LevelUp);
            _level = level;
        }
    }
}
