"""The emitter is shared by every FigCraft project: Figma-Custom-MCP/figcraft_kit (set FIGMA_CUSTOM_MCP if it lives elsewhere)."""
import os, sys

REPO = os.environ.get("FIGMA_CUSTOM_MCP") or os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../../../Tools/Figma-Custom-MCP")
sys.path.append(os.path.abspath(REPO))
from figcraft_kit.emit import emit, image, inst, ref  # noqa: E402,F401
