# G2 Camp Content A/B v1

Date: 2026-09-02

## Question

For the fixed D2 Act I-inspired hub, compare free GeNa Map Builder composition with the project director-style pipeline under the currently imported purchased assets.

## A — Free GeNa Map Builder

- Evidence: `build/evidence/g2-gena-map-builder-smoke.png`
- Owner: GeNa Map Builder decides roads and lots.
- Result: rejected for the production hub.
- Findings:
  - road topology is a generic town grid rather than the campfire-centred hub Blueprint;
  - building scale and role distribution are not tied to shrine, tents, forge, trader, guard, gate, or fixed 45-degree gameplay composition;
  - visually or technically unadmitted prefab variants can enter the result, including magenta material outliers;
  - fast as an automation-ceiling smoke test, but unsuitable as the fixed camp authoring owner.

## B — Concept/Layout → Blueprint → Gaia/GeNa controlled Presets

- Evidence: `build/evidence/g2-rogue-encampment-concept-hub-v1.png`
- Gameplay evidence:
  - `build/evidence/g2-rogue-encampment-gameplay-central-v1.png`
  - `build/evidence/g2-rogue-encampment-gameplay-entrance-v1.png`
  - `build/evidence/g2-rogue-encampment-gameplay-forge-v1.png`
- Owner: Blueprint fixes macro composition; Gaia owns terrain/fringe; GeNa owns roads, palisade, role anchors, and constrained dressing.
- Current technical result: pass as an isolated authoring candidate.
  - top-level GeNa role instances: 178;
  - nested purchased records are reported separately and no longer inflate density;
  - central/forge/guard/shrine/tent/trader clusters: 13/27/20/21/27/18;
  - road-clearance violations: 0;
  - palisade/structure overlaps: 0;
  - elevated dressing roots: 0.
- Current visual result: not yet accepted or promoted.
- Remaining visual blockers:
  - central convergence is continuous but too geometric;
  - functional clusters need more explicit semantic composition and transition dressing;
  - terrain/path edge variation is below the Golden Look reference;
  - loose-looking defence props need a role-level visual admission pass.

## Decision

Keep A only as a compatibility and automation-ceiling baseline. Continue B as the production method:

`paired concept/layout → Blueprint macro constraints → GeNa single-role anchors and audited cluster Presets → constrained local dressing → fixed 45-degree captures`

Do not buy more camp assets until B exhausts the already purchased palette. Do not promote the current B candidate until its remaining visual blockers pass a new fixed-camera content review.
