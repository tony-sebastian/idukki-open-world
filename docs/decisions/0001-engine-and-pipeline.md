# 0001 - Engine and build pipeline

Date: 2026-12-26. Status: accepted.

## Context
The game must run on ordinary Windows PCs first, be portable to Linux, macOS and Android, integrate with Steam
and Epic, and be developed mostly by an AI agent working in a small cloud Linux workspace (2 CPU cores, no GPU),
with no gaming PC and no budget.

## Options considered
- **Unreal Engine 5**: best top-end visuals and character tools, but needs a strong Windows PC for the editor
  and for builds, cannot package Windows builds from Linux, and does not fit free hosted CI.
- **Godot 4**: fully open, no licence, lightest; weakest high-end rendering and built-in open-world tooling.
- **Unity 6 (URP)**: middle ground. Runs headless on Linux, builds Windows from Linux, scales from weak to
  strong GPUs, large ecosystem, official agent tooling.

## Decision
Unity 6.3 LTS with the Universal Render Pipeline. World data stays engine-neutral (`WorldData/`) so the world
can be moved to another engine if the team and hardware change.

## Consequences
- Each developer needs their own free Unity Personal licence (limit: USD 200,000 revenue and funding per year,
  then Unity Pro per seat). Licences are machine-bound and are never committed.
- A fresh cloud workspace must install the editor and be signed in by the account owner through Unity's
  sign-in link before it can open the project.
- URP is used instead of HDRP so one renderer covers low-end PCs and Android.
