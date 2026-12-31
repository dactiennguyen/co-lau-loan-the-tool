"""npc_art.py / npc_check.py cho NPC M30 (npcs_m30.py), M31 (npcs_m31.py), M33 (npcs_m33.py), M34 (npcs_m34.py) và map 1 (npcs_m1.py) mà không sửa npcs.py:
  python3 m30.py npc_art <lệnh> <khoá> ...      như npc_art.py
  python3 m30.py npc_check <lệnh> ...           như npc_check.py"""
import runpy
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import npcs  # noqa: E402
from npcs_m30 import SPECS_M30  # noqa: E402
from npcs_m31 import SPECS_M31  # noqa: E402
from npcs_m33 import SPECS_M33  # noqa: E402
from npcs_m34 import SPECS_M34  # noqa: E402
from npcs_m1 import SPECS_M1  # noqa: E402

npcs.SPECS.update(SPECS_M30)
npcs.SPECS.update(SPECS_M31)
npcs.SPECS.update(SPECS_M33)
npcs.SPECS.update(SPECS_M34)
npcs.SPECS.update(SPECS_M1)
tool = sys.argv[1]
sys.argv = [str(HERE / f'{tool}.py')] + sys.argv[2:]
runpy.run_path(str(HERE / f'{tool}.py'), run_name='__main__')
