using System;
using System.Collections.Generic;
using UnityEngine;

namespace DarklightKnight
{
    public enum GameLanguage
    {
        RU = 0,
        EN = 1
    }

    public static class Loc
    {
        private const string PrefKey = "DLK_Language";
        private static bool _loaded;
        private static GameLanguage _current = GameLanguage.RU;

        public static event Action OnLanguageChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _loaded = false;
            OnLanguageChanged = null;
        }

        public static GameLanguage Current
        {
            get
            {
                if (!_loaded)
                {
                    _loaded = true;
                    _current = (GameLanguage)Mathf.Clamp(PlayerPrefs.GetInt(PrefKey, (int)GameLanguage.RU), 0, 1);
                }
                return _current;
            }
            set
            {
                if (!_loaded)
                {
                    _loaded = true;
                    _current = (GameLanguage)Mathf.Clamp(PlayerPrefs.GetInt(PrefKey, (int)GameLanguage.RU), 0, 1);
                }
                if (_current == value) return;
                _current = value;
                PlayerPrefs.SetInt(PrefKey, (int)_current);
                PlayerPrefs.Save();
                OnLanguageChanged?.Invoke();
            }
        }

        public static void ToggleLanguage()
        {
            Current = Current == GameLanguage.RU ? GameLanguage.EN : GameLanguage.RU;
        }

        private static readonly Dictionary<string, (string ru, string en)> Table = new Dictionary<string, (string, string)>
        {
            // Main Menu
            ["menu.play"] = ("ИГРАТЬ", "PLAY"),
            ["menu.heroes"] = ("ГЕРОИ", "HEROES"),
            ["menu.settings"] = ("НАСТРОЙКИ", "SETTINGS"),
            ["menu.controls"] = ("УПРАВЛЕНИЕ", "CONTROLS"),
            ["menu.credits"] = ("ТИТРЫ", "CREDITS"),
            ["menu.quit"] = ("ВЫХОД", "QUIT"),
            ["menu.subtitle"] = ("Рогалик в кромешной тьме", "A Roguelike in Pitch Darkness"),
            ["menu.controls_title"] = ("УПРАВЛЕНИЕ", "CONTROLS"),
            ["menu.controls_body"] = (
                "WASD / Стрелки      — Движение\n" +
                "Мышь + ЛКМ          — Прицел и огонь\n" +
                "ПКМ / Q             — Маяк усиливает урон\n" +
                "Пробел / Shift      — Рывок с неуязвимостью\n" +
                "1 / 2 / Tab / Колесо — Смена оружия\n" +
                "E                   — Взаимодействие / Подбор\n" +
                "H                   — Выбор героя (в Хабе)\n" +
                "R                   — Быстрый перезапуск забега\n" +
                "Esc / F3            — Пауза / Счётчик FPS",
                "WASD / Arrows       — Move\n" +
                "Mouse + LMB         — Aim & Shoot\n" +
                "RMB / Q             — Flare boosts damage\n" +
                "Space / Shift       — Dash (i-frames)\n" +
                "1 / 2 / Tab / Scroll — Switch Weapon\n" +
                "E                   — Interact / Pick up\n" +
                "H                   — Hero Roster (in Hub)\n" +
                "R                   — Quick Restart Run\n" +
                "Esc / F3            — Pause / FPS Counter"
            ),
            ["menu.credits_title"] = ("ТИТРЫ", "CREDITS"),
            ["menu.credits_body"] = (
                "DARKLIGHT KNIGHT\n\n" +
                "• 0x72 — 16x16 DungeonTileset II\n" +
                "• pixelfx — Библиотека пиксельных VFX\n" +
                "• Tiny5 & Play (OFL)\n\n" +
                "Код, 2D-освещение, босс, оружие, UI и музыка — Darklight Studio.",
                "DARKLIGHT KNIGHT\n\n" +
                "• 0x72 — 16x16 DungeonTileset II\n" +
                "• pixelfx — Pixel VFX Library\n" +
                "• Tiny5 & Play (OFL)\n\n" +
                "Code, 2D Lighting, Boss, Weapons, UI & Audio — Darklight Studio."
            ),

            // Common Buttons
            ["menu.close"] = ("ЗАКРЫТЬ [ESC]", "CLOSE [ESC]"),
            ["ui.back"] = ("НАЗАД", "BACK"),
            ["ui.close"] = ("ЗАКРЫТЬ", "CLOSE"),
            ["ui.resume"] = ("ПРОДОЛЖИТЬ", "RESUME"),
            ["ui.return_hub"] = ("В ХАБ", "RETURN TO HUB"),
            ["ui.main_menu"] = ("ГЛАВНОЕ МЕНЮ", "MAIN MENU"),
            ["ui.retry"] = ("ЗАНОВО", "QUICK RETRY"),
            ["ui.play_again"] = ("ИГРАТЬ СНОВА", "PLAY AGAIN"),
            ["ui.on"] = ("ВКЛ", "ON"),
            ["ui.off"] = ("ВЫКЛ", "OFF"),
            ["ui.ready"] = ("ГОТОВ", "READY"),
            ["ui.empty"] = ("ПУСТО", "EMPTY"),
            ["ui.max"] = ("МАКС", "MAX"),
            ["ui.buy"] = ("КУПИТЬ", "BUY"),
            ["ui.select"] = ("ВЫБРАТЬ", "SELECT"),
            ["ui.active"] = ("ВЫБРАН", "ACTIVE"),

            // Settings
            ["settings.title"] = ("НАСТРОЙКИ", "SETTINGS"),
            ["settings.language"] = ("ЯЗЫК / LANGUAGE", "LANGUAGE"),
            ["settings.lang_name"] = ("РУССКИЙ", "ENGLISH"),
            ["settings.sfx"] = ("ЗВУКИ (SFX)", "SFX VOLUME"),
            ["settings.music"] = ("МУЗЫКА", "MUSIC VOLUME"),
            ["settings.fullscreen"] = ("ПОЛНЫЙ ЭКРАН", "FULLSCREEN"),
            ["settings.fps"] = ("СЧЁТЧИК FPS (F3)", "FPS COUNTER (F3)"),

            // Hero Select
            ["heroes.title"] = ("ВЫБОР ГЕРОЯ", "CHOOSE YOUR HERO"),
            ["heroes.hint"] = ("Золото {0}  •  Герои открываются навсегда", "Gold {0}  •  Heroes unlock permanently"),
            ["heroes.buy"] = ("Открыть за {0}з", "Unlock for {0}g"),
            ["heroes.recruit"] = ("{0} • Открыть навсегда за {1}з", "{0} • Unlock permanently for {1}g"),
            ["hub.rented"] = ("Оружие уже арендовано на следующий забег", "Already rented for the next run"),
            ["heroes.hub_hint"] = ("[H] Выбор героя", "[H] Heroes"),
            ["heroes.stats"] = ("HP {0}  ЩТ {1}  МН {2}", "HP {0}  SH {1}  EN {2}"),

            // HUD & Banners
            ["hud.hub"] = ("ХАБ-СВЯТИЛИЩЕ", "SANCTUARY HUB"),
            ["hud.sanctuary_hub"] = ("ХАБ-СВЯТИЛИЩЕ", "SANCTUARY HUB"),
            ["hud.hub_hero_hint"] = ("[H] Выбор героя", "[H] Choose Hero"),
            ["hud.floor"] = ("< ЭТАЖ {0} >", "< FLOOR {0} >"),
            ["hud.minimap_floor"] = ("ЭТ {0}/{1} • {2}", "FL {0}/{1} • {2}"),
            ["hud.room_cleared"] = ("КОМНАТА ЗАЧИЩЕНА!", "ROOM CLEARED!"),
            ["hud.room_cleared_sub"] = ("Врата открыты • Забери награду", "Gates Unlocked • Claim Your Loot"),
            ["hud.hp"] = ("HP", "HP"),
            ["hud.shd"] = ("ЩТ", "SHD"),
            ["hud.en"] = ("МН", "EN"),
            ["hud.gold"] = ("ЗОЛ", "GOLD"),
            ["hud.empty_slot"] = ("Пустой слот", "Empty Slot"),
            ["hud.flare_ready"] = ("МАЯК [ПКМ/Q] ГОТОВ", "FLARE [RMB/Q] READY"),
            ["hud.flare_cd"] = ("МАЯК {0:0.0}с", "FLARE {0:0.0}s"),
            ["hud.knight"] = ("ПРОКЛЯТЫЙ РЫЦАРЬ", "CURSED KNIGHT"),
            ["hud.guardian"] = ("ДРЕВНИЙ СТРАЖ", "ELDER GUARDIAN"),
            ["toast.floor_win"] = (" ПОВЕРЖЕН!", " VANQUISHED!"),
            ["light.guide"] = ("Q • Брось маяк. У маяков и жаровен враги уязвимы", "Q • Throw a flare. Flares and lit braziers expose enemies"),
            ["hud.boss_name"] = ("УЗНИК БЕЗДНЫ", "VOID WARDEN"),
            ["hud.boss_phase2"] = ("УЗНИК БЕЗДНЫ • ЯРОСТЬ", "VOID WARDEN • ENRAGED"),
            ["hud.boss_enraged"] = (" • ЯРОСТЬ", " • ENRAGED"),
            ["hud.flare"] = ("Маяк", "Flare"),
            ["hud.dash"] = ("Рывок", "Dash"),
            ["hud.cooldown"] = ("{0:0.0}с", "{0:0.0}s"),
            ["hud.biome_1"] = ("Затопленный склеп", "Sunken Crypt"),
            ["hud.biome_2"] = ("Мшистые катакомбы", "Mossy Catacombs"),
            ["hud.biome_3"] = ("Святилище Бездны", "Void Sanctum"),
            ["toast.floor_enter"] = ("ЭТАЖ {0} / {1} — {2}", "FLOOR {0} / {1} — {2}"),
            ["toast.boss_awakens"] = ("БОСС: УЗНИК БЕЗДНЫ ПРОБУДИЛСЯ!", "BOSS: VOID WARDEN AWAKENS!"),
            ["toast.boss_vanquished"] = ("УЗНИК БЕЗДНЫ ПОВЕРЖЕН!", "VOID WARDEN VANQUISHED!"),

            // Room Types
            ["room.Start"] = ("СТАРТ", "START"),
            ["room.Combat"] = ("БОЙ", "COMBAT"),
            ["room.Treasure"] = ("КЛАД", "TREASURE"),
            ["room.Shrine"] = ("АЛТАРЬ", "SHRINE"),
            ["room.Event"] = ("СОБЫТИЕ", "EVENT"),
            ["room.Exit"] = ("ПОРТАЛ", "PORTAL"),

            // Perks
            ["perk.title"] = ("ВЫБЕРИ ДАР ТЬМЫ", "CHOOSE A DARKLIGHT RELIC"),
            ["perk.subtitle"] = ("Кликни карточку или нажми [1] / [2] / [3]", "Click a card or press [1] / [2] / [3]"),
            ["perk.new_relic"] = ("НОВЫЙ ДАР", "NEW RELIC"),
            ["perk.rank"] = ("РАНГ {0}", "RANK {0}"),

            // Pause / End
            ["pause.title"] = ("ПАУЗА", "PAUSED"),
            ["pause.resume"] = ("ПРОДОЛЖИТЬ [ESC]", "RESUME [ESC]"),
            ["pause.settings"] = ("НАСТРОЙКИ", "SETTINGS"),
            ["pause.sfx"] = ("ЗВУКИ", "SFX VOL"),
            ["pause.music"] = ("МУЗЫКА", "MUSIC VOL"),
            ["pause.hub"] = ("В ХАБ", "RETURN TO HUB"),
            ["pause.menu"] = ("ГЛАВНОЕ МЕНЮ", "MAIN MENU"),
            ["end.death_title"] = ("ТЫ ПАЛ ВО ТЬМЕ", "YOU FELL INTO THE DARK"),
            ["end.defeat_title"] = ("ТЫ ПАЛ ВО ТЬМЕ", "YOU FELL INTO THE DARK"),
            ["end.defeat_sub"] = ("Золото сохранено. Улучшайся в Кузнице Душ.", "Your gold is kept. Upgrade at the Soul Forge."),
            ["end.victory_title"] = ("ТЬМА ПОВЕРЖЕНА!", "DARKNESS CONQUERED!"),
            ["end.victory_sub"] = ("Узник Бездны повержен. Свет вернулся!", "The Void Warden is vanquished. Light returns!"),
            ["end.retry"] = ("ЗАНОВО", "QUICK RETRY"),
            ["end.play_again"] = ("ИГРАТЬ СНОВА", "PLAY AGAIN"),
            ["end.stats"] = ("ЭТАЖ: {0} / {1}\nВРАГОВ УБИТО: {2}   (ВСЕГО: {3})\nЗОЛОТО ЗАБЕГА: +{4}з   (БАНК: {5}з)", "FLOOR REACHED: {0} / {1}\nENEMIES SLAIN: {2}   (TOTAL: {3})\nRUN GOLD: +{4}g   (BANK: {5}g)"),

            // Hub Upgrade UI
            ["forge.title"] = ("КУЗНИЦА ДУШ — УЛУЧШЕНИЯ", "SOUL FORGE - UPGRADES"),
            ["forge.coins"] = ("ЗОЛОТО: {0}", "GOLD: {0}"),
            ["forge.hp"] = ("Макс. здоровье (+1 HP)", "Max Health (+1 HP)"),
            ["forge.shield"] = ("Макс. щит (+1 Щит)", "Max Shield (+1 Shield)"),
            ["forge.lantern"] = ("РАДИУС ФОНАРЯ", "LANTERN RADIUS"),
            ["forge.lantern_desc"] = ("+12% к дальности света за уровень", "+12% Vision Range per level"),
            ["forge.energy"] = ("Макс. мана (+25 EN)", "Max Mana (+25 EN)"),
            ["forge.max_hp"] = ("МАКС. ЗДОРОВЬЕ", "MAX HP"),
            ["forge.max_hp_desc"] = ("+1 к макс. здоровью за уровень", "+1 Max Health per level"),
            ["forge.max_shield"] = ("МАКС. ЩИТ", "MAX SHIELD"),
            ["forge.max_shield_desc"] = ("+1 к макс. щиту за уровень", "+1 Max Shield per level"),
            ["forge.max_energy"] = ("МАКС. МАНА", "MAX ENERGY"),
            ["forge.max_energy_desc"] = ("+25 к макс. мане за уровень", "+25 Max Energy per level"),
            ["forge.lv"] = ("УР {0}/{1}", "LV {0}/{1}"),
            ["forge.maxed"] = ("МАКС", "MAXED"),
            ["forge.buy"] = ("КУПИТЬ ({0}з)", "BUY ({0}g)"),
            ["toast.already_full"] = ("УЖЕ ПОЛНОЕ!", "ALREADY FULL!"),

            // Interact Prompts
            ["hub.play_hero"] = ("Выбрать: {0} ({1}HP/{2}ЩТ/{3}МН) | {4}", "Play {0} ({1}HP/{2}SH/{3}EN) | {4}"),
            ["hub.enter_dungeon"] = ("Войти в Тёмное Подземелье (Этаж 1)", "Enter Dark Dungeon (Floor 1)"),
            ["hub.soul_forge"] = ("Кузница Душ (Постоянные улучшения)", "Soul Forge (Permanent Upgrades)"),
            ["interact.chest"] = ("Открыть сундук с сокровищами", "Open Treasure Chest"),
            ["interact.shrine"] = ("Принять благословение кузницы", "Receive Forge Blessing"),
            ["interact.portal_next"] = ("Спуститься на следующий этаж", "Descend to Next Floor"),
            ["interact.portal_victory"] = ("Забрать победу!", "Claim Victory!"),

            // Hub Landmark World Labels
            ["world.portal"] = ("ПОРТАЛ В ПОДЗЕМЕЛЬЕ", "DUNGEON PORTAL"),
            ["world.forge"] = ("КУЗНИЦА ДУШ", "SOUL FORGE"),
            ["world.armory"] = ("ОРУЖЕЙНАЯ", "ARMORY"),
            ["world.dummy"] = ("МАНЕКЕН", "DUMMY"),
            ["world.records"] = ("РЕКОРДЫ", "RECORDS"),

            // Clear Shrines, Statues, Events & Toasts
            ["prompt.shrine_lantern"] = ("Благословение Кузни: +22% радиус фонаря (бесплатно)", "Forge Blessing: +22% Lantern Radius (Free)"),
            ["prompt.shrine_shield"] = ("Благословение Кузни: +1 макс. щит (бесплатно)", "Forge Blessing: +1 Max Shield (Free)"),
            ["prompt.shrine_energy"] = ("Благословение Кузни: +30 макс. маны (бесплатно)", "Forge Blessing: +30 Max Mana (Free)"),
            ["toast.shrine_lantern"] = ("БЛАГОСЛОВЕНИЕ КУЗНИ: +22% К РАДИУСУ ФОНАРЯ!", "FORGE BLESSING: +22% LANTERN RADIUS!"),
            ["toast.shrine_shield"] = ("БЛАГОСЛОВЕНИЕ КУЗНИ: +1 К МАКС. ЩИТУ!", "FORGE BLESSING: +1 MAX SHIELD!"),
            ["toast.shrine_energy"] = ("БЛАГОСЛОВЕНИЕ КУЗНИ: +30 К МАКС. МАНЕ!", "FORGE BLESSING: +30 MAX MANA!"),
            ["callout.shrine_lantern"] = ("+22% ФОНАРЬ!", "+22% LANTERN!"),
            ["callout.shrine_shield"] = ("+1 МАКС. ЩИТ!", "+1 MAX SHIELD!"),
            ["callout.shrine_energy"] = ("+30 МАКС. МН!", "+30 MAX EN!"),

            ["prompt.statue_clear"] = ("Помолиться статуе (15з — +1 урон / +20% темп / Дар Тьмы)", "Pray to Statue (15g — +1 DMG / +20% Rate / Perk)"),
            ["toast.need_gold"] = ("НУЖНО {0} ЗОЛОТА!", "NEED {0} GOLD!"),
            ["toast.statue_dmg"] = ("ДАР СТАТУИ: +1 К УРОНУ ВСЕГО ОРУЖИЯ!", "STATUE BLESSING: +1 ALL WEAPON DAMAGE!"),
            ["toast.statue_firerate"] = ("ДАР СТАТУИ: +20% К СКОРОСТРЕЛЬНОСТИ!", "STATUE BLESSING: +20% FIRE RATE!"),
            ["toast.statue_speed"] = ("ДАР СТАТУИ: +20% К СКОРОСТИ БЕГА!", "STATUE BLESSING: +20% MOVE SPEED!"),
            ["toast.statue_perk"] = ("ДАР СТАТУИ: {0} — {1}", "STATUE PERK: {0} — {1}"),
            ["callout.dmg_up"] = ("+1 УРОН!", "+1 DMG!"),
            ["callout.firerate_up"] = ("+20% ТЕМП!", "+20% RATE!"),
            ["callout.speed_up"] = ("+20% СКОРОСТЬ!", "+20% SPEED!"),

            ["prompt.well_clear"] = ("Бросить монету (10з — Лечение / Оружие / Мана, ост. {0}/3)", "Toss Coin (10g — Heal / Weapon / Mana, {0}/3 left)"),
            ["toast.well_full"] = ("ДАР КОЛОДЦА: ПОЛНОЕ ЗДОРОВЬЕ И МАНА!", "WELL BLESSING: FULL HP & FULL MANA!"),
            ["toast.well_weapon"] = ("ДАР КОЛОДЦА: {0}!", "WELL GIFT: {0}!"),
            ["toast.well_energy"] = ("ДАР КОЛОДЦА: +60 МАНЫ!", "WELL GIFT: +60 MANA!"),
            ["toast.well_jackpot"] = ("ДАР КОЛОДЦА! +60 МАНЫ!", "WELL GIFT! +60 MANA!"),
            ["toast.well_empty"] = ("БУЛЬК! Колодец промолчал...", "SPLASH! The well echoes silently..."),
            ["callout.full_restore"] = ("ПОЛНОЕ HP И МН!", "FULL HP & EN!"),
            ["callout.jackpot"] = ("+60 МН", "+60 EN"),

            ["toast.blood_need_hp"] = ("НУЖНО БОЛЬШЕ 2 HP ДЛЯ КРОВАВОГО ПАКТА!", "NEED > 2 HP FOR BLOOD PACT!"),
            ["toast.blood_weapon"] = ("КРОВАВЫЙ ПАКТ! +40 МН и {0}", "BLOOD PACT! +40 EN & {0}"),
            ["toast.blood_energy"] = ("КРОВАВЫЙ ПАКТ! +40 МАНЫ", "BLOOD PACT! +40 MANA"),
            ["callout.blood_pact"] = ("-2 HP / +40 МН!", "-2 HP / +40 EN!"),

            ["prompt.merchant_talk"] = ("Поговорить с Торговцем Теней", "Talk to Shadow Merchant"),
            ["prompt.merchant_weapon"] = ("Купить {0} ({1}з)", "Buy {0} ({1}g)"),
            ["prompt.merchant_hp"] = ("Купить зелье лечения +3 HP ({0}з)", "Buy Health Potion +3 HP ({0}g)"),
            ["prompt.merchant_mana"] = ("Купить колбу маны +80 МН ({0}з)", "Buy Mana Flask +80 EN ({0}g)"),
            ["toast.merchant_talk"] = ("ТОРГОВЕЦ: «Лучший товар во всей тьме...»", "MERCHANT: \"Finest wares in the dark...\""),
            ["toast.merchant_bought"] = ("КУПЛЕНО: {0}!", "BOUGHT: {0}!"),
            ["toast.merchant_hp"] = ("ЗЕЛЬЕ ЛЕЧЕНИЯ: +3 HP!", "HEALTH POTION: +3 HP!"),
            ["toast.merchant_mana"] = ("КОЛБА МАНЫ: +80 МН!", "MANA FLASK: +80 EN!"),

            ["toast.mimic_ambush"] = ("ЭТО МИМИК! ЗАСАДА!", "IT'S A MIMIC AMBUSH!"),
            ["toast.mimic_slain"] = ("МИМИК ПОВЕРЖЕН! РЕДКОЕ ОРУЖИЕ!", "MIMIC SLAIN! RARE LOOT!"),
            ["toast.trial_start"] = ("ИСПЫТАНИЕ ТЬМЫ! ВЫЖИВИ В ЗАСАДЕ!", "DARKNESS TRIAL! SURVIVE THE AMBUSH!"),
            ["toast.trial_complete"] = ("ИСПЫТАНИЕ ПРОЙДЕНО! ВЫБЕРИ БОНУСНЫЙ ДАР!", "TRIAL COMPLETE! CHOOSE A BONUS PERK!"),

            ["toast.chest_open"] = ("+{0} HP • {1}з • ОРУЖИЕ", "+{0} HP • {1}g • WEAPON"),
            ["toast.equipped"] = ("ЭКИПИРОВАНО: {0}", "EQUIPPED: {0}"),
            ["prompt.pickup_weapon_stats"] = ("Взять {0} [Урон {1} | {2} МН]", "Pick up {0} [DMG {1} | {2} EN]"),
            ["stats.summary"] = ("Убийств: {0}  |  Побед: {1}  |  Золото: {2}", "Kills: {0}  |  Wins: {1}  |  Gold: {2}"),

            // Pause Perks & Build Inspector
            ["pause.active_perks"] = ("АКТИВНЫЕ ДАРЫ И БИЛД", "ACTIVE RELICS & BUILD"),
            ["pause.no_perks"] = ("Пока нет даров.\nПроходи порталы этажей и испытания Тьмы!", "No relics yet.\nClear floor portals and Darkness Trials!"),
            ["pause.build_stats"] = ("Урон +{0}  |  Темп {1}%  |  Скорость {2}%  |  Фонарь {3:0.0}м", "DMG +{0}  |  Rate {1}%  |  Speed {2}%  |  Lantern {3:0.0}m"),
            ["hud.perk_hint"] = ("Наведи на иконку дара или нажми [ESC]", "Hover a relic icon or press [ESC]"),

            // Combat VFX Callouts
            ["vfx.crit"] = ("КРИТ!", "CRIT!"),
            ["vfx.no_mana"] = ("НЕТ МАНЫ!", "NO MANA!"),
            ["vfx.shield_hit"] = ("ЩИТ!", "SHIELD!"),
            ["prompt.pickup_weapon"] = ("Взять {0} ({1} EN)", "Pick up {0} ({1} EN)"),
            ["prompt.chest"] = ("Открыть сундук", "Open Treasure Chest"),
            ["prompt.shrine"] = ("Принять благословение кузницы", "Receive Forge Blessing"),
            ["prompt.portal_next"] = ("Спуститься на след. этаж", "Descend to Next Floor"),
            ["prompt.portal_victory"] = ("Забрать победу!", "Claim Victory!"),
            ["prompt.hub_portal"] = ("Войти в Тёмное Подземелье (Этаж 1)", "Enter Dark Dungeon (Floor 1)"),
            ["prompt.hub_forge"] = ("Кузница Душ (Постоянные улучшения)", "Soul Forge (Permanent Upgrades)"),
            ["prompt.hub_rack"] = ("{0} • На один забег за {1}з", "{0} • Rent for one run for {1}g"),
            ["prompt.hub_stats"] = ("Рекорды (Этаж: {0} | Побед: {1})", "Records (Best Floor: {0} | Wins: {1})"),
            ["prompt.hub_hero"] = ("Выбрать {0} ({1}HP/{2}ЩТ/{3}МН)", "Play as {0} ({1}HP/{2}SH/{3}EN)"),
            ["prompt.buy"] = ("Купить {0} ({1}g)", "Buy {0} ({1}g)"),
            ["prompt.blood_altar"] = ("Кровавый пакт (-2 HP -> Эпик оружие +40 EN)", "Blood Pact (-2 HP -> Epic Weapon +40 EN)"),
            ["prompt.statue"] = ("Помолиться статуе (15g -> Дар)", "Pray to Statue (15g -> Random Blessing)"),
            ["prompt.well"] = ("Бросить монету в колодец (10g, {0}/3)", "Toss Coin in Well (10g, {0}/3)"),
            ["prompt.mimic"] = ("Открыть подозрительный сундук", "Open Suspicious Chest"),
            ["prompt.challenge"] = ("Испытание Тьмы (Засада -> Бонусный перк!)", "Darkness Trial (Ambush -> Bonus Perk!)"),
        };

        public static string Get(string key)
        {
            if (Table.TryGetValue(key, out var pair))
            {
                return Current == GameLanguage.RU ? pair.ru : pair.en;
            }
            return key;
        }

        public static string Format(string key, params object[] args)
        {
            return string.Format(Get(key), args);
        }

        public static string RoomTypeName(RoomType type)
        {
            return Get($"room.{type}");
        }

        public static string BiomeName(int floor)
        {
            return floor switch
            {
                1 => Get("hud.biome_1"),
                2 => Get("hud.biome_2"),
                _ => Get("hud.biome_3")
            };
        }

        public static string HeroName(HeroSO hero)
        {
            if (hero == null) return Current == GameLanguage.RU ? "Рыцарь" : "Knight";
            if (Current == GameLanguage.EN) return hero.heroName;
            return hero.passive switch
            {
                HeroPassive.IronGuard => "Рыцарь",
                HeroPassive.EagleEye => "Следопыт",
                HeroPassive.ManaConduit => "Пиромант",
                HeroPassive.Executioner => "Ассасин",
                HeroPassive.AlchemicalBrew => "Алхимик",
                HeroPassive.HaloRadiance => "Серафим",
                _ => hero.heroName
            };
        }

        public static string HeroPassiveDesc(HeroPassive passive)
        {
            return (Current == GameLanguage.RU, passive) switch
            {
                (true, HeroPassive.IronGuard) => "Ударная волна при рывке",
                (true, HeroPassive.EagleEye) => "22% крит и быстрый рывок",
                (true, HeroPassive.ManaConduit) => "+5 маны со сфер и яркая магия",
                (true, HeroPassive.Executioner) => "+1 урон и +15% скорость атаки",
                (true, HeroPassive.AlchemicalBrew) => "+1 к лечению и широкий фонарь",
                (true, HeroPassive.HaloRadiance) => "Быстрый щит и золотой ореол",
                (false, HeroPassive.IronGuard) => "Dash Shockwave",
                (false, HeroPassive.EagleEye) => "22% Crit & Fast Dash",
                (false, HeroPassive.ManaConduit) => "+5 Orb Mana & Bright Spells",
                (false, HeroPassive.Executioner) => "+1 Damage & +15% Attack Speed",
                (false, HeroPassive.AlchemicalBrew) => "+1 Bonus Heal & Wide Lantern",
                (false, HeroPassive.HaloRadiance) => "Fast Shield & Golden Halo",
                _ => ""
            };
        }

        public static string PerkTitle(PerkId id)
        {
            return (Current == GameLanguage.RU, id) switch
            {
                (true, PerkId.BrightLantern) => "Яркий фонарь",
                (true, PerkId.RicochetRounds) => "Рикошет",
                (true, PerkId.RapidShield) => "Быстрый щит",
                (true, PerkId.ShatterFlash) => "Осколочная вспышка",
                (true, PerkId.EnergyVampire) => "Энерговампир",
                (true, PerkId.TwinFlares) => "Двойной маяк",
                (true, PerkId.ShadowDash) => "Теневой рывок",
                (true, PerkId.DarkVitality) => "Живучесть тьмы",
                _ => PerkSystem.GetInfo(id).title
            };
        }

        public static string PerkDesc(PerkId id)
        {
            return (Current == GameLanguage.RU, id) switch
            {
                (true, PerkId.BrightLantern) => "+25% к радиусу света фонаря за каждый ранг.",
                (true, PerkId.RicochetRounds) => "+1 отскок пуль от стен за каждый ранг.",
                (true, PerkId.RapidShield) => "+1 к макс. щиту и ускорение восстановления щита.",
                (true, PerkId.ShatterFlash) => "Убийство врага выпускает световые осколки (4+2 за ранг).",
                (true, PerkId.EnergyVampire) => "+15 маны мгновенно за убийство (+15 за ранг).",
                (true, PerkId.TwinFlares) => "+1 дополнительный маяк, быстрее КД и шире свет.",
                (true, PerkId.ShadowDash) => "Рывок на 25% чаще и выпускает ледяную волну.",
                (true, PerkId.DarkVitality) => "+2 к макс. HP и мгновенное лечение +2 HP.",
                (false, PerkId.BrightLantern) => "+25% lantern radius per rank to pierce deeper through the dark.",
                (false, PerkId.RicochetRounds) => "+1 wall bounce on all player projectiles per rank.",
                (false, PerkId.RapidShield) => "+1 Max Shield and faster shield recharge per rank.",
                (false, PerkId.ShatterFlash) => "Defeated foes erupt into damaging light shards (4+2 per rank).",
                (false, PerkId.EnergyVampire) => "Restore +15 mana on enemy kill (+15 per rank).",
                (false, PerkId.TwinFlares) => "+1 extra flare beacon per throw, faster cooldown & wider glow.",
                (false, PerkId.ShadowDash) => "25% faster dash cooldown and releases a frost nova.",
                (false, PerkId.DarkVitality) => "+2 Max HP and immediately restore +2 HP.",
                _ => PerkSystem.GetInfo(id).description
            };
        }

        public static string WeaponName(WeaponSO weapon)
        {
            if (weapon == null) return Get("hud.empty_slot");
            if (Current == GameLanguage.EN) return weapon.weaponName;
            return weapon.weaponName switch
            {
                "Energy Pistol" => "Энергопистолет",
                "Plasma Katana" => "Плазменная катана",
                "Plasma SMG" => "Плазменный ПП",
                "Dragon Flamethrower" => "Огнемёт дракона",
                "Twin Pulse Blasters" => "Парные бластеры",
                "Flash Shotgun" => "Дробовик-вспышка",
                "Frost Void Wand" => "Жезл мороза",
                "Homing Star Wand" => "Звёздный жезл",
                "Arcane Fire Staff" => "Посох огня",
                "Chain Lightning Staff" => "Посох молний",
                "Neon Rail-Laser" => "Рельсотрон",
                "Shadow Sniper" => "Теневая снайперка",
                "Sunburst Launcher" => "Солнечный гранатомёт",
                "Ice Fork" => "Ледяная вилка",
                "Cinder Drum" => "Пепломёт",
                "Thorn Bow" => "Терновник",
                "Orbit Coil" => "Орбита",
                "Daybreak" => "Рассвет",
                "Night Tide" => "Прилив тьмы",
                "Void Gravity Cannon" => "Гравипушка бездны",
                _ => weapon.weaponName
            };
        }

        public static string WeaponRarityName(WeaponRarity rarity)
        {
            return (Current == GameLanguage.RU, rarity) switch
            {
                (true, WeaponRarity.Common) => "Обычное",
                (true, WeaponRarity.Uncommon) => "Необычное",
                (true, WeaponRarity.Rare) => "Редкое",
                (true, WeaponRarity.Epic) => "Эпическое",
                (true, WeaponRarity.Legendary) => "Легендарное",
                _ => rarity.ToString()
            };
        }
    }
}
