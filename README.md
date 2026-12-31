# HitYa
Github repo for the up and coming legendary mobile game HitYa!\
developed for Yuval as a token of our appreciation

## Team Members!
Noam Eilat.\
Valeri Balan.\
Amit Lachmann.

## The Game
You hit a stick-man with a bat as strong as you can so it will travel the farthest. \
You need to hit it hard, but also the placement of the hit matters.\
The further it flies, the higher score you get.\
During each round you will earn points/gold you can spend on upgrades to the bat.\
As you progress, you level up, giving you points you can use to upgrade the stick-man stats/bounciness.\
There will be daily quests that grant you a limited time power-up/multiplier for the score, based on the quest's difficulty.\
And More (features and details that gives the game more depth). 🏏🚶‍♂️‍➡️

## Architecture
The game starts in the Bootstrap scene (first in the Scene List). Bootstrap signs in to Unity Gaming Services, fetches Remote Config, loads the save (Cloud Save), creates Settings and Coins, and only then opens Home. Home leads to Map and Shop, and Map leads through Loading to Level. The Services assembly never references the Game assembly.

# Recording and screenshots for Milestone 2:
https://drive.google.com/drive/folders/1G64X6NFM81XLDe_l3rAP5Q_RN46nhx2G?usp=sharing

# Architecture Diagram for Milestone 3:
<img width="800" height="533" alt="Architecture Diagram" src="https://github.com/user-attachments/assets/a3951145-b07d-49f3-b929-5ce5e8aad8fc" />

# Economy Sheet for Milestone 4:
https://docs.google.com/spreadsheets/d/1YK_5_2cNn3UXlHhu1a1o5z-_FmRATv3tCJDeEjC9_dQ/edit?usp=sharing

# Dataflow diagram for Milestone 6:
<img width="5948" height="8192" alt="Unity Cloud Save Game Persistence Flow-2026-12-10-130844" src="https://github.com/user-attachments/assets/65249ebc-b75a-4c75-9201-343d0559d76f" />

# Account Videos for Milestone 6:
https://drive.google.com/drive/folders/10puEpb2co2E0BxfxIe_AAaa82loawtBV?usp=sharing

# Analytics for Milestone 7:
The event plan is in [EVENTS.md](EVENTS.md).

Custom events arriving in the Event Browser (`development`):

![Event Browser](docs/analytics/events_recorded.png)

Funnel "Core Loop - First Bat Purchase":

![Funnel steps](docs/analytics/funnel_steps.png)
![Funnel results](docs/analytics/funnel_results.png)

Game Override "More coins per run" (`metersPerCoin` 8 instead of 10 for 50% of players):

![Override details](docs/analytics/override_details.png)
![Override content](docs/analytics/override_content.png)

`config_assigned` event with the `assignment_id`:

![config_assigned](docs/analytics/config_assigned.png)

# Milestone 8 Survive a kill videos:
https://drive.google.com/drive/folders/1t0FjMkF_ZqMIZr-eFTN8idrdmB89Ie2I?usp=sharing

# Milestone 8 Return Reminder screenshots:
https://drive.google.com/drive/folders/1FLWLlH3SvPUUyMgj38cZQXNiMhy9I8JX?usp=sharing

# Milestone 9 Ad Video:
https://drive.google.com/drive/folders/1evZf6wwcRa-UC9t45Ec_4RSaUr5as8LP?usp=sharing
