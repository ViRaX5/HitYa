# HitYa — Analytics Event Plan

This document defines the custom analytics events sent by **HitYa!** to Unity Gaming Services (UGS) Analytics (`development` environment during testing).  
All event names use `snake_case` in the past tense. Parameter names and types below must match **Unity Cloud Dashboard → Analytics → Event Manager** character-for-character.

---

## Custom Events

| Event | When It Is Sent | Parameters (`Type`) | Question It Answers |
| :--- | :--- | :--- | :--- |
| `config_assigned` | In `Bootstrap`, right after Remote Config finishes fetching | `assignment_id` (`String`), `meters_per_coin` (`Integer`) | Which Remote Config / Game Override group and coin rate did this player receive? |
| `level_started` | When the `Level` scene opens | `level_index` (`Integer`), `bat_id` (`Integer`), `bat_name` (`String`), `coins_balance` (`Integer`) | How many runs do players start per map, and which bat are they bringing in? |
| `level_ended` | Once in `RoundOver`, when the stickman stops and distance coins are awarded | `level_index` (`Integer`), `distance_m` (`Integer`), `coins_earned` (`Integer`), `launch_angle` (`Integer`), `launch_power` (`Integer`), `perfect_bounces` (`Integer`), `max_bounces` (`Integer`), `duration_sec` (`Integer`), `stars` (`Integer`, currently `0`), `next_map_unlocked` (`Boolean`, currently `false`) | How far do players fly, how many coins and perfect bounces (out of their available bounce count) do they earn, and how long does a run take? |
| `perfect_bounce_resolved` | In `PerfectBounce`, once per landing attempt when the bounce resolves (only fires when `max_bounces > 0`) | `level_index` (`Integer`), `bounce_number` (`Integer`, 1-indexed attempt in the run), `result_str` (`String`: `"hit"`, `"missed"`, `"spam_blocked"`), `distance_m` (`Integer`) | Is the perfect-bounce timing window balanced across consecutive bounces, or are players missing / triggering anti-spam on specific attempts? |
| `run_exited_early` | In `PauseMenu`, when the player leaves a run via Retry or Home before landing | `level_index` (`Integer`), `exit_action` (`String`: `"retry"`, `"home"`), `distance_m` (`Integer`) | Are players abandoning or restarting runs early (for example, after a weak hit)? |
| `shop_opened` | When the `Shop` scene opens | `source` (`String`: `"home"`, `"home_currency"`, or `"game_over"`), `coins_balance` (`Integer`), `gems_balance` (`Integer`), `owned_bats_count` (`Integer`), `equipped_bat_id` (`Integer`) | Where do players enter the shop from, and how much currency/progress do they have when they arrive? |
| `daily_deal_clicked` | In `ShopMenu`, when the player taps the Remote Config Daily Deal banner | `bat_id` (`Integer`), `discount_pct` (`Integer`), `can_afford` (`Boolean`) | Does the Daily Deal banner draw attention, and can players afford the discounted bat? |
| `item_acquired` | In `ShopMenu`, immediately after a bat purchase succeeds | `bat_id` (`Integer`), `bat_name` (`String`), `price` (`Integer`), `is_daily_deal` (`Boolean`), `coins_after` (`Integer`) | Which bats do players buy, do Daily Deals drive purchases, and how many coins remain afterward? |
| `bat_equipped` | In `ShopMenu`, when the player equips an already-owned bat | `bat_id` (`Integer`), `bat_name` (`String`), `power_bonus_pct` (`Integer`) | Do players actually switch to and play with the bats they own? |
| `daily_gift_claimed` | In `CoinShopMenu`, when the player claims the Daily Gift on the Shop's COINS tab (once per UTC day; a refused press sends nothing) | `gems_reward` (`Integer`), `coins_reward` (`Integer`), `gems_balance` (`Integer`, after the claim), `coins_balance` (`Integer`, after the claim) | How many players come back each day for the gift, and do the gems they collect lead to coin pack purchases? |
| `tutorial_replayed` | In `SettingsMenu`, when the player taps Replay Tutorial | `source` (`String`: `"settings"`), `coins_balance` (`Integer`) | Are players replaying the tutorial because the controls or bounce timing weren't clear on the first run? |

> **Placeholders for upcoming features:** `stars` (`0`) and `next_map_unlocked` (`false`) are included now so the schema is ready when star ratings and distance-based map unlocking are implemented. Each has a clear `TODO` comment in code marking where to wire the real value later.

---

## Core Loop Funnel

**Funnel Name:** `Core Loop — First Bat Purchase`

```text
gameStarted (standard UGS event)
  → level_started
  → level_ended
  → shop_opened
  → item_acquired
```

**What this funnel measures:**  
Tracks how many players who open the game actually start a run, finish a run to earn coins, visit the Shop, and convert by buying a bat upgrade. The biggest drop between two adjacent steps shows where to focus design or economy tuning next.

---

## Unique Parameters Checklist (for Event Manager)

Parameters in Unity Analytics are shared across events within an environment, so create each parameter once in **Event Manager (`development`)** with the exact name and type below, then assign it to the relevant events:

| Parameter Name | UGS Type | Used In |
| :--- | :--- | :--- |
| `assignment_id` | `String` | `config_assigned` |
| `meters_per_coin` | `Integer` | `config_assigned` |
| `level_index` | `Integer` | `level_started`, `level_ended`, `perfect_bounce_resolved`, `run_exited_early` |
| `bat_id` | `Integer` | `level_started`, `daily_deal_clicked`, `item_acquired`, `bat_equipped` |
| `bat_name` | `String` | `level_started`, `item_acquired`, `bat_equipped` |
| `coins_balance` | `Integer` | `level_started`, `shop_opened`, `daily_gift_claimed`, `tutorial_replayed` |
| `distance_m` | `Integer` | `level_ended`, `perfect_bounce_resolved`, `run_exited_early` |
| `coins_earned` | `Integer` | `level_ended` |
| `launch_angle` | `Integer` | `level_ended` |
| `launch_power` | `Integer` | `level_ended` |
| `perfect_bounces` | `Integer` | `level_ended` |
| `max_bounces` | `Integer` | `level_ended` |
| `duration_sec` | `Integer` | `level_ended` |
| `stars` | `Integer` | `level_ended` |
| `next_map_unlocked` | `Boolean` | `level_ended` |
| `bounce_number` | `Integer` | `perfect_bounce_resolved` |
| `result_str` | `String` | `perfect_bounce_resolved` |
| `exit_action` | `String` | `run_exited_early` |
| `source` | `String` | `shop_opened`, `tutorial_replayed` |
| `gems_balance` | `Integer` | `shop_opened`, `daily_gift_claimed` |
| `owned_bats_count` | `Integer` | `shop_opened` |
| `equipped_bat_id` | `Integer` | `shop_opened` |
| `discount_pct` | `Integer` | `daily_deal_clicked` |
| `can_afford` | `Boolean` | `daily_deal_clicked` |
| `price` | `Integer` | `item_acquired` |
| `is_daily_deal` | `Boolean` | `item_acquired` |
| `coins_after` | `Integer` | `item_acquired` |
| `power_bonus_pct` | `Integer` | `bat_equipped` |
| `gems_reward` | `Integer` | `daily_gift_claimed` |
| `coins_reward` | `Integer` | `daily_gift_claimed` |
