"""Chạy một công cụ mob-art (feet_gap.py, preview.py, ...) với khuôn ảo 191010 của Kim Ngưu đã đăng ký (spec.py).

    python3 ai/dai_thu_vuong/run.py feet_gap.py ai/dai_thu_vuong/kim_nguu/out 102430 191010
"""
import runpy
import sys
from pathlib import Path

MOB = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(MOB))
import ai.dai_thu_vuong.spec  # noqa: E402,F401  (đăng ký mob_sheets.SCALED[191010])

tool = sys.argv[1]
sys.argv = [tool] + sys.argv[2:]
runpy.run_path(str(MOB / tool), run_name='__main__')
