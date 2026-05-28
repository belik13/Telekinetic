# Telekinetic

Космический survival-шутер от первого лица. Игрок пилотирует разведывательный
корабль «Прометей», застрявший в астероидном поясе. Обычного оружия нет — только
**гравитационная перчатка**: захватывай астероиды на расстоянии, удерживай их
перед прицелом, швыряй обратно — в другие астероиды или используй как живой
щит. Нужно пережить пять волн нарастающей сложности.

> Разработано на **Unity 6 LTS (6000.4.8f1)**, URP.

---



## Сюжет

Прыжковый двигатель «Прометея» повреждён в секторе Дельта-7. Бортовой ИИ **ARIA**
сообщает: помощь придёт через несколько минут, а сейчас в зоне корабля плотный
поток астероидов. Активирована гравитационная перчатка — единственный способ
выжить. На протяжении пяти волн ARIA комментирует ситуацию, обучает базовым
механикам и предупреждает о критическом состоянии корпуса.

Цель — пережить **пять волн нарастающей сложности** и дождаться окна для
повторного прыжка.

---

## Управление

| Действие              | Кнопка       |
|-----------------------|--------------|
| Осмотреться           | Мышь         |
| Захватить астероид    | ЛКМ (Idle)   |
| Бросить астероид      | ЛКМ (Hold)   |
| Отпустить без броска  | ПКМ (Hold)   |
| Пауза / Возобновить   | Escape       |
| Выйти из паузы в меню | UI кнопка    |

Цвет прицела меняется на оранжевый, когда в фокусе захватываемый астероид.

---

## Реализованные механики ТЗ

### #10 — Physics-Based Manipulation (основа геймплея)

Главная механика: **гравитационная перчатка** (`TelekineticGlove`). Реализована
через `Physics.SphereCast` из камеры и **velocity targeting** Rigidbody —
астероид плавно подтягивается к точке перед прицелом, при броске ему
напрямую устанавливается линейная скорость, после броска физика обрабатывает
столкновение естественно.

Особенности:

- Захват ограничен по массе (`maxGrabMass = 50`), радиусу
  (`maxGrabDistance = 50`) и **энергии** (трата при удержании 5 ед./сек,
  реген 15 ед./сек, бросок стоит 20 ед.). Если энергия падает до нуля —
  принудительный отпуск.
- Удерживаемый астероид **не становится kinematic** — он остаётся динамическим
  Rigidbody, поэтому может физически принять на себя удар другого астероида
  («щит-механика» из ТЗ).
- Если удерживаемый астероид разрушается от удара, перчатка автоматически
  переходит в Idle через подписку на `OnAsteroidDestroyed`.

### #6 — Управление траекторией метеоритов

Прямое следствие #10 — пока перчатка держит астероид, игрок управляет его
положением плавным трекингом за прицелом (`linearVelocity = (target − pos) ×
holdSmoothing` с clamp по `maxPullSpeed`, чтобы не было «скачков» от дальнего
захвата). После броска траектория полностью контролируется физикой Unity.

### #5 — Разрушение метеоритов

Большой астероид при разрушении разлетается на **3 средних**, средний — на
**3 малых**, малый исчезает в облаке частиц. Векторы разлёта — случайные
направления `Random.onUnitSphere × Random.Range(6, 14)`. Реализовано через
`AsteroidFragmenter` (статический помощник) + цепочка ссылок `Large.fragmentPrefab
→ Medium → Small`. Чтобы фрагменты не убивали сами себя при появлении в зоне
взрыва — `spawnGracePeriod = 0.25s`.

Дополнительно: каждый астероид считает урон от столкновения как
`impactForce × otherMass × 0.1`, что даёт натуральную физическую разрушаемость
по цепочке (брошенный Large крошит несколько Medium за пролёт).

---

## Использованные технологии Unity

| Технология | Где используется |
|---|---|
| **URP 17.4.0** (Universal Render Pipeline) | Рендеринг сцены, postFX volumes, custom shader |
| **Cinemachine 3.1.4** | `CinemachineCamera` с HardLockToTarget+RotateWithFollowTarget на CameraTarget. `CinemachineImpulseSource` на корпусе генерирует тряску при попадании, `CinemachineImpulseListener` на vcam её отрабатывает |
| **Input System 1.19** | Новый Input System, `InputActions.inputactions` с map `Player` (Look / Grab / Release / Pause), C#-обёртка `PlayerInput` |
| **Visual Effects** | Эффекты Grab Field / Asteroid Explosion / Ship Impact через `ParticleSystem` (URP Particles/Unlit, Additive); архитектура `VFXController` обрабатывает spawn по событиям `GameEvents` |
| **Custom Shader (URP HLSL)** | `Telekinetic/GrabFieldGlow` — Fresnel rim + screen-space refraction через `_CameraOpaqueTexture`. Применяется на сфере-обёртке вокруг захваченного астероида |
| **TextMeshPro** | Весь UI (HUD, главное меню, нарратив ARIA) |
| **ScriptableObject** | `AsteroidConfig`, `WaveConfig`, `GloveSettings`, `NarrativeMessage`, `NarrativeSequence` |
| **UnityEngine.Pool.ObjectPool** | Object Pooling для астероидов (3 пула по размерам) |
| **GPU Resident Drawer + GPU Instancing** | Включён в URP Asset (`Instanced Drawing`). Один общий `Asteroid_Material` с `enableInstancing = true` для всех трёх размеров |
| **Запекание освещения (Mixed)** | DirectionalLight в Mixed mode, ShipBody помечен Static, Reflection Probe в кокпите, Light Probes Group из 15 пробников вокруг корабля |
| **LOD Groups** | `LODGroup` на каждом префабе астероида с cull-порогом 1% screen height |
| **Occlusion Culling** | Static-разметка корпуса + bake данных через `StaticOcclusionCulling.Compute()` |
| **PlayerPrefs** | Громкости master / sfx / music сохраняются между сессиями (`AudioManager`) |

---

## Архитектура

### Event-driven через `GameEvents`

Никаких `FindObjectOfType` в Update, никаких singleton'ов «в каждом классе».
Центральный статический класс `Telekinetic.Core.GameEvents` объявляет все
события игрового цикла:

```csharp
OnGameStarted / OnGameOver / OnGameWon
OnWaveStarted(int) / OnWaveCompleted(int)
OnAsteroidSpawned / Destroyed / Shattered / Grabbed / Released / Thrown
OnShipHealthChanged(cur, max) / OnShipHit(Vector3)
OnEnergyChanged(cur, max) / OnScoreChanged(int)
```

Каждая система **публикует** свои изменения через `RaiseXxx` методы и
**подписывается** на интересующие события в `OnEnable` / `OnDisable`.
Например, `HUDController` подписан на `OnShipHealthChanged`, `OnEnergyChanged`,
`OnScoreChanged` и `OnWaveStarted` — не знает, кто их публикует.

### ScriptableObject-конфиги

Все числовые параметры (сила броска, HP астероида, длительность волны, длина
лучей перчатки и т.д.) вынесены в `.asset` файлы. Дизайнер может балансить
игру без перекомпиляции кода.

### Component-based

Каждый MonoBehaviour делает одну вещь:

- `PlayerInput` — обёртка над Input System
- `PlayerLook` — повороты камеры
- `TelekineticGlove` — захват/удержание/бросок
- `Asteroid` — физика и разрушение астероида
- `AsteroidPool` — пулинг
- `AsteroidSpawner` — корутина волн
- `ShipHealth` — HP корабля
- `ShipDamageReceiver` — приём урона + Impulse
- `GameManager` — state machine, пауза, restart
- `ScoreSystem` — счёт
- `NarrativeSystem` + `NarrativeTriggers` — диалоги ARIA
- `VFXController` / `AudioManager` — глобальные диспетчеры эффектов и звука
- `HUDController`, `CrosshairController`, `WaveAnnouncer`, `HudButton` — UI


## Оптимизация

Покрытие чек-листа из ТЗ §8:

1. **Object Pooling** — `UnityEngine.Pool.ObjectPool<Asteroid>` по одному пулу
   на размер (capacity 20/50/100, max 50/150/300).
2. **Запекание освещения** — DirectionalLight в `Mixed`, `ShipBody`
   помечен `ContributeGI | OccluderStatic | OccludeeStatic |
   ReflectionProbeStatic | BatchingStatic`.
3. **Reflection Probe** — `ReflectionProbe_Cockpit` в позиции игрока,
   Baked mode, box projection, 20×10×20.
4. **Light Probes Group** — 15 пробников (8 углов 6×4×6-бокса + 6 граней +
   центр) вокруг Player.
5. **Batching** — **GPU Resident Drawer** включён в `PC_RPAsset`
   (`m_GPUResidentDrawerMode: 1`). BatchRendererGroup Variants = Keep All.
6. **GPU Instancing** — `Asteroid_Material.enableInstancing = true`, один
   материал для всех трёх размеров.
7. **Occlusion Culling** — статика размечена, данные запечены через
   `StaticOcclusionCulling.Compute()`.
8. **LOD Groups** — `LODGroup` на каждом asteroid prefab с cull-порогом 1%
   screen height.
9. **Sphere Collider** на астероидах — быстрее mesh collider.
10. **Continuous CCD** на астероидах — чтобы быстро летящие куски не
    «протыкали» корпус.
11. **VFX лимиты** — `maxParticles = 100..300`, one-shot эффекты автоматически
    уничтожаются через `oneShotLifetime`.
12. **Pause не ломает narrative** — `NarrativeSystem` работает на unscaled
    time, поэтому реплики Game Over / Win проигрываются на `timeScale = 0`.
