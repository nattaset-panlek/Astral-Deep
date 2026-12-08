# Astral Deep RENEW

Unity 6000.4 (URP, Input System). Space game with two modes: GalaxyMap (overview map) and SystemView (main gameplay, flying inside a star system).

Before changing code, read:
- `Docs/Architecture.md`: modes, module boundaries, roadmap, open questions
- `Docs/CodingStandards.md`: naming, `#region` order, asmdef rules, input rules

Key rules: one asmdef per module under `Assets/AstralDeep/`; GalaxyMap and SystemView never reference each other; Input System only; no tags/`GameObject.Find`; deterministic `System.Random` for anything generated from galaxy data.

The Unity Editor is usually open with the Pipeline package; drive it with the `unity` CLI (`unity command script recompile`, `unity command console get`, `unity command test run`, `unity command editor invoke_menu "Astral Deep/Build Main Scene"`).
