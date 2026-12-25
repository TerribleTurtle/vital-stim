# Vital Stim

Adds a single-use `1x1` emergency surgical stimulant injector (`SURG`) for SPT `5.0.x` and SPT `4.1.x`.

Server-only (`SPT_Runtime/user/mods/VitalStim/`) with zero client DLLs, zero custom Unity bundles, and zero third-party mod dependencies.

## Downloads by SPT version

| Your SPT Version | Archive | Notes |
| :--- | :--- | :--- |
| SPT `5.0.x` | `VitalStim-2.0.0.zip` | `.NET 10` (`~5.0.0`), includes Server Information Center config editor support |
| SPT `4.1.x` | `VitalStim-1.0.0.zip` | `.NET 10` (`~4.1.0`), includes Server Information Center config editor support |

## What it does

`SURG` fits in an Injector Case and fixes one blacked body part in `2` stationary seconds instead of `16` seconds for a CMS kit or `20` seconds for a Surv12. You pay for that speed in permanent max-HP loss and a delayed crash once the fight is over.

- 2-second stationary surgery: The game locks movement during the `2`-second injection, just like a surgery kit. You cannot sprint while injecting.
- Steeper max-HP cut: Retains `15%` to `30%` of the limb's max HP at Surgery Lv0 (vanilla CMS retains `25%` to `45%`; Surv12 retains `60%` to `72%`).
- Short regen, delayed crash: Restores the part at `1` HP, runs `+1.5 HP/s` for `10s` (`15 HP` total) so stray chip damage won't black it out right away, then applies `30s` Hands Tremor plus `-10` Energy and `-10` Hydration (`-0.5/s` for `20s`) after a `20s` delay.
- Targeting and full-health use: Because `SURG` is a stimulator with active buffs, using it at full health (or when only an unrepairable Thorax is blacked) still consumes the charge. On quick-use, vanilla stimulator targeting checks Head first, so standalone Vital Stim can restore a blacked Head, Stomach, arm, or leg. Repairing a blacked Thorax requires a client surgery mod such as [Vital Surgery](https://sp-mod.com/mod/3693/vital-surgery).
- Economy and loot: Sold by Therapist LL3 for `50,000 RUB` (`3` per restock) with a `25,000 RUB` Handbook value so trader sellback never turns a profit. Craft `2x` at Medstation Lv2 (`1x Propital + 1x Pile of Meds + 1x Disposable Syringe`, `60m`), or find rare spawns in medical containers and high-tier stimulator spots (skipping the Ground Zero tutorial).
- Vanilla visuals: Clones the `SJ12` injector model and animations with a violet background and `SURG` tag, avoiding custom `.bundle` files and quest-turn-in stimulators.

## Install

1. Stop your SPT server.
2. Pick the matching archive (`VitalStim-2.0.0.zip` for SPT `5.0.x`, or `VitalStim-1.0.0.zip` for SPT `4.1.x`) and extract it into your SPT root folder (the folder containing `SPT_Runtime/`):
   ```text
   <SPT_Root>/
   └── SPT_Runtime/
       └── user/mods/VitalStim/
           ├── LICENSE
           ├── VitalStim.dll
           └── config.json
   ```
3. Start the server and confirm the startup line in the console:
   ```text
   [VitalStim] Ready v2.0.0 (tpl=694e766974616c7374696d01, maxHp=1, retention=15-30%, buffs=4, flea=50000 RUB, therapist=LL3 @ 50000 RUB, craft=Medstation Lv2 x2, loot=18 maps x0.35).
   ```

> [!NOTE]
> FIKA Co-op: Install on the SPT server host only. Clients and Headless hosts don't need any files.

## Configuration (SIC `/configs` or `config.json`)

Edit settings live in SPT's built-in Server Information Center Config Editor (`/configs` -> Vital Stim) or in `SPT_Runtime/user/mods/VitalStim/config.json`. If one field in `config.json` has the wrong JSON type, the loader resets only that field and keeps the rest of your edits.

| Setting | Default | What it does |
| :--- | :---: | :--- |
| `enabled` | `true` | Enables trader stock, craft, and loot spawns. Item and buff templates stay registered while `false` so existing saves load cleanly. |
| `maxHpResource` | `1` | Uses per injector (`1` = single-shot). |
| `useTimeSeconds` | `2.0` | Stationary injection time in seconds (`0.5` to `60`). |
| `healthPenaltyMin` / `healthPenaltyMax` | `15` / `30` | Retained max-HP percentage range on a restored limb (higher retains more max HP). |
| `backgroundColor` | `"violet"` | Stash cell background color (`"violet"`, `"orange"`, `"red"`, `"blue"`, `"green"`, `"yellow"`, `"grey"`, `"black"`, `"default"`). |
| `enableStimulatorBuffs` | `true` | Enables the post-surgery micro-regen and delayed tremor/energy/hydration drain. |
| `regenHealthRatePerSecond` / `regenDurationSeconds` | `1.5` / `10` | Immediate `+HP/s` rate and duration (`1s` delay). |
| `debuffDelaySeconds` | `20` | Delay in seconds before tremor and energy/hydration drain start. |
| `tremorDurationSeconds` | `30` | Hands Tremor duration in seconds. |
| `energyDrainPerSecond` / `hydrationDrainPerSecond` / `drainDurationSeconds` | `-0.5` / `-0.5` / `20` | Per-second Energy and Hydration rates and drain window (`-10` total each by default). |
| `handbookPriceRoubles` / `fleaPriceRoubles` | `25000` / `50000` | Base Handbook price (used for trader sellback and uninstall refunds) and fixed Flea price. |
| `useLiveFleaPriceAnchor` / `fleaPriceAnchorMultiplier` | `false` / `0.55` | Derives Flea price from live `(Propital + CMS) * multiplier`, floored at `handbookPriceRoubles`. |
| `addTherapistOffer` / `therapistPriceRoubles` / `therapistLoyaltyLevel` / `therapistBuyLimit` | `true` / `50000` / `3` / `3` | Therapist rouble offer settings (`0` buy limit disables the per-restock cap). |
| `enableMedstationCraft` / `medstationLevel` / `craftTimeSeconds` / `craftOutputCount` | `true` / `2` / `3600` / `2` | Hideout Medstation craft settings. |
| `enableLootSpawns` / `lootSpawnWeightMultiplier` | `true` / `0.35` | Scales static and loose medical/stimulator spawn weights (`0` disables loot injection). |
| `safeUninstallMode` / `safeUninstallRefundRoubles` | `false` / `true` | Scrubs all `SURG` references from saved profiles on server boot and optionally mails Handbook rouble refunds. |

## Safe uninstall

Because `SURG` is a custom item template, deleting a server mod while injectors still sit in your stash, mail, or Hideout production queue can leave orphaned template IDs in your profile.

1. Set `"safeUninstallMode": true` in `config.json` (or toggle it in SIC `/configs` and save to disk).
2. Start `SPT.Server` once and wait for:
   ```text
   [VitalStim] SafeUninstallMode complete: ... 0 references remaining across N profiles — safe to delete mod.
   ```
3. Stop the server and delete `SPT_Runtime/user/mods/VitalStim/`.

While `safeUninstallRefundRoubles` is `true`, owned injectors removed from your PMC/Scav inventory, unclaimed reward mail, insurance, BTR deliveries, and active Flea listings are refunded via system mail at `handbookPriceRoubles` (`25,000 RUB` each, split into `500,000 RUB` stacks).

## Building from source

1. Install the [.NET 10 SDK](https://dotnet.microsoft.com/download).
2. Optional: copy `.env.example` to `.env` and point `SPT5_DIR` / `SPT4_DIR` at local SPT installs to enable live `SPT_Data` parity tests.
3. Build, test, and package both tracks:

```powershell
dotnet build VitalStim.slnx -c Release
dotnet test VitalStim.slnx -c Release --no-build
dotnet build VitalStim.slnx -c Release -p:SptTarget=Spt41
dotnet test VitalStim.slnx -c Release --no-build -p:SptTarget=Spt41
pwsh -NoProfile -File release.ps1 -Target Spt50 -PackageOnly
pwsh -NoProfile -File release.ps1 -Target Spt41 -PackageOnly
```

## How this is built

AI writes the code; I handle the design, testing, and maintenance.

## License and bugs

- MIT License ([LICENSE](LICENSE))
- [Report a Bug](https://github.com/TerribleTurtle/vital-stim/issues/new?template=bug_report.yml): include your SPT version, mod version, and `[VitalStim]` lines from your server log.
