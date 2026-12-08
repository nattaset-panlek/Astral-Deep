"""Sample data for every mockup: one place for the numbers, so the screens agree (idea from Aura Fishing's data/codex.ts).
Source: Docs/GameplayDesign.md §2-6 (credits, prices, recipe, cargo). Change a value here, not in a screen module.
State shown: docked at Rimside Dock after the first delivery, before assembling the scanner (§6 row "ถึงท่าริมวง")."""

BALANCE = 110                      # 40 start + 70 delivery
REWARD = 70                        # delivery job, either direction
SURVEY_REWARD = 45                 # scan report (locked until the scanner is fitted)
SELL = {"Scrap metal": 10, "Sensor core": 40}   # credits each
CARGO = {"Scrap metal": 2, "Sensor core": 1}    # the wreck set
CARGO_CAP = 3
SCANNER_PRICE = 180
WORKSHOP_FEE = 100
RECIPE = {"Scrap metal": 2, "Sensor core": 1}

CARGO_USED = sum(CARGO.values())
CARGO_VALUE = sum(SELL[k] * n for k, n in CARGO.items())   # 60
SHORT_TO_BUY = max(0, SCANNER_PRICE - BALANCE)              # 70

assert (CARGO_USED, CARGO_VALUE, SHORT_TO_BUY) == (3, 60, 70), "sample numbers drifted from GameplayDesign §6"
