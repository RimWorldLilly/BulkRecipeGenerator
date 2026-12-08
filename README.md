# Bulk Recipe Generator (Lilly Edition)

This repository contains an independently packaged Lilly Edition of **Bulk Recipe Generator**, based on the original mod by Lowlofir and the continued work by Mlie.

Original project: https://ludeon.com/forums/index.php?topic=48838.0
Original/continued Steam Workshop page: https://steamcommunity.com/sharedfiles/filedetails/?id=2377889028

## Description

Generates bulk variants for recipes with short crafting times.

The mod scans recipes on game launch and creates bulk variants for eligible recipes, multiplying ingredient counts, product counts, and work amount. Configure integer multipliers from 2x to 1,000,000x in the mod settings, then enable only the multipliers you want. Recipe variants are generated for enabled multipliers when the game starts, so changes require a restart.

Right-click the original recipe in the **Add bill** list to see its bulk variants.

## Features

- Configure and enable recipe multipliers.
- Generate bulk variants for eligible recipes.
- Configure the maximum work amount for recipes that receive bulk variants.
- Configure handling of products with quality.

## Compatibility

- Supported game version: RimWorld 1.7.
- Requires Harmony.
- Recipes from other mods may be supported, but compatibility with every mod combination has not been verified.

Safe to add to existing saves. Before removing the mod, remove bills that use recipes added by this mod. The original continued project provides a settings option to help remove those bills.

## Installation

1. Download or clone this repository.
2. Place the mod folder inside `RimWorld/Mods/`.
3. Enable Harmony and **Bulk Recipe Generator (Lilly Edition)** in the RimWorld mod list.

This edition uses the package ID `lilly.bulkrecipegenerator`. Because this is a separately packaged edition, it is not the same package ID as other distributions of Bulk Recipe Generator. Do not install multiple editions side by side unless you intentionally want separate mod identities.

## Credits and license

- Original mod: **Lowlofir** — Bulk Recipe Generator.
- Continued work: **Mlie**.
- Lilly Edition: independently packaged and maintained in this repository by Lilly.
- License: MIT. See [LICENSE.md](LICENSE.md) for the retained copyright and license notices.

When redistributing this mod or substantial portions of its source, retain all applicable copyright and license notices from the original and continued work.
