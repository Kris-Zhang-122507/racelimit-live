using UnityEngine;

namespace RaceLimit
{
    // The player's choices from the menus, kept between runs (PlayerPrefs): the circuit, car and team, session type,
    // assists, display, graphics and sound. Applied to the car and the display when a session starts.
    public static class RaceSettings
    {
        public const string MenuScene = "RaceLimit Menu";

        static int I(string k, int d) { return PlayerPrefs.GetInt("RaceLimit." + k, d); }
        static void I_(string k, int v) { PlayerPrefs.SetInt("RaceLimit." + k, v); }

        public static int Assists { get { return I("assists", 0); } set { I_("assists", value); } }   // 0 lots, 1 some, 2 none
        public static int Session { get { return I("session", 0); } set { I_("session", value); } }   // 0 practice, 1 hot laps, 2 time trial, 3 race
        public static int RaceLaps { get { return I("raceLaps", 1); } set { I_("raceLaps", value); } }   // 0: 3 laps, 1: 5, 2: 10, 3: a quarter of the real distance, 4: all of it
        public static int AiLevel { get { return I("aiLevel", 1); } set { I_("aiLevel", value); } }     // 0 easy … 3 expert
        public static int Weather { get { return Mathf.Clamp(I("weather", RLWeather.RANDOM), 0, 4); } set { I_("weather", value); } } // (RLWeather.PlanNames; time trials are always dry)
        public static int GridStart { get { return I("gridStart", 1); } set { I_("gridStart", value); } } // 0 pole, 1 the middle, 2 the back
        public static int GridSize { get { return I("gridSize", 0); } set { I_("gridSize", value); } }   // 0: 10 cars, 1: 20
        // race rules: a formation lap first; yellow flags, the safety car and the virtual safety car; damage from hits; starting with the clutch
        public static bool FormationLap { get { return I("formation", 1) == 1; } set { I_("formation", value ? 1 : 0); } }
        public static int Dial { get { return I("dial", 0); } set { I_("dial", value); } } // (which speedometer: HudLayout.DialNames)
        // cameras: what C goes through (0 the main five, 1 all of them), whether the view swings back when you let go, how wide it is, how fast it turns
        public static int CameraKey { get { return I("camKey", 0); } set { I_("camKey", value); } }
        public static bool LookStays { get { return I("lookStays", 0) == 1; } set { I_("lookStays", value ? 1 : 0); } }
        public static int CameraAngle { get { return Mathf.Clamp(I("camAngle", 1), 0, 2); } set { I_("camAngle", value); } }
        public static int LookSpeed { get { return Mathf.Clamp(I("lookSpeed", 1), 0, 2); } set { I_("lookSpeed", value); } }
        // the safety car's lights: flashing, as on the real one, or steady like every other light in the game
        public static bool SafetyCarFlash { get { return I("scFlash", 1) == 1; } set { I_("scFlash", value ? 1 : 0); } }
        public static bool LockUps { get { return I("lockUps", 0) == 1; } set { I_("lockUps", value ? 1 : 0); } } // (whether the front wheels can lock with ABS off)
        public static bool SafetyCar { get { return I("safetyCar", 1) == 1; } set { I_("safetyCar", value ? 1 : 0); } }
        // damage: 0 off, 1 light (a hit slows the car, but never puts you out), 2 full (a big crash ends your race)
        public static readonly string[] DamageNames = { "Off", "Light", "Full" };
        public static int Damage { get { return Mathf.Clamp(I("damage2", 1), 0, 2); } set { I_("damage2", value); } }
        // the car's mirrors: 0 off, 1 the ones on the car, 2 also a rear-view strip at the top of the screen
        public static readonly string[] MirrorNames = { "Off", "On the car", "Car and screen" }, MirrorShort = { "Off", "Car", "Car and screen" };
        // glow, star spikes, beams and lens flare: off, soft in every camera, or as each camera would show them (soft from the cockpit)
        public static int LightFx { get { return Mathf.Clamp(I("lightFx", 2), 0, 2); } set { I_("lightFx", value); } }
        public static readonly string[] LightFxNames = { "Off", "Soft", "Camera" };
        public static int Mirrors { get { return Mathf.Clamp(I("mirrors", 1), 0, 2); } set { I_("mirrors", value); } }
        public static bool ClutchStart { get { return I("clutchStart", 0) == 1; } set { I_("clutchStart", value ? 1 : 0); } }
        public static int HudSize { get { return I("hudSize", 0); } set { I_("hudSize", value); } }   // 0 normal, 1 large, 2 extra large
        public static bool AutoGears { get { return I("autoGears", 1) == 1; } set { I_("autoGears", value ? 1 : 0); } }
        public static bool FullHud { get { return I("fullHud", 1) == 1; } set { I_("fullHud", value ? 1 : 0); } }
        public static float HudScale { get { return HudSize == 2 ? 1.4f : HudSize == 1 ? 1.2f : 1f; } }

        // the team radio: 0 off, 1 words on the screen, 2 voice and words; how much they talk; your engineer (0 and 1: your team's two; from 2: anyone's);
        // how your driver talks (0 mild, 1 angry, 2 swears, beeped out), whether you hear them, which voice; what the engineer calls you; the microphone
        public static readonly string[] RadioNames = { "Off", "Words only", "Voice and words" }, RadioTalkNames = { "Only what matters", "Normal", "A lot" }, LanguageNames = { "Mild", "Angry", "Swears, beeped" };
        public static int Radio { get { return Mathf.Clamp(I("radio", 2), 0, 2); } set { I_("radio", value); } }
        public static int RadioTalk { get { return Mathf.Clamp(I("radioTalk", 1), 0, 2); } set { I_("radioTalk", value); } }
        public static int Engineer { get { return Mathf.Clamp(I("engineer", 0), 0, 21); } set { I_("engineer", value); } }
        public static int RadioLanguage { get { return Mathf.Clamp(I("radioLanguage", 1), 0, 2); } set { I_("radioLanguage", value); } }
        public static bool DriverVoice { get { return I("driverVoice", 1) == 1; } set { I_("driverVoice", value ? 1 : 0); } }
        public static int DriverVoiceKind { get { return Mathf.Clamp(I("driverVoiceKind", 0), 0, 1); } set { I_("driverVoiceKind", value); } }
        public static string DriverName { get { return PlayerPrefs.GetString("RaceLimit.driverName", ""); } set { PlayerPrefs.SetString("RaceLimit.driverName", value); } }
        public static bool RadioMic { get { return I("radioMic", 0) == 1; } set { I_("radioMic", value ? 1 : 0); } }
        public static int RadioVolume { get { return I("radioVolume", 9); } set { I_("radioVolume", Mathf.Clamp(value, 0, 10)); } } // 0–10
        // tyre temperatures and flat spots: TyreSet.Names
        public static int TyreHeat { get { return Mathf.Clamp(I("tyreHeat", 1), 0, 2); } set { I_("tyreHeat", value); } }

        // the car
        public static int Era { get { return I("era", 2026); } set { I_("era", value); } }
        public static string Team { get { return PlayerPrefs.GetString("RaceLimit.team", "RACELIMIT"); } set { PlayerPrefs.SetString("RaceLimit.team", value); } }
        // the circuit: the scene last chosen, and day or night there
        public static string LastTrack { get { return PlayerPrefs.GetString("RaceLimit.lastTrack", ""); } set { PlayerPrefs.SetString("RaceLimit.lastTrack", value); } }
        public static int TimeOfDay { get { return I("timeOfDay", 0); } set { I_("timeOfDay", value); } } // 0 as in real life, 1 day, 2 night
        // graphics and sound
        public static int Graphics { get { return I("graphics", 1); } set { I_("graphics", value); } }   // 0 low, 1 medium, 2 high, 3 ultra
        public static bool ShowFps { get { return I("fps", 0) == 1; } set { I_("fps", value ? 1 : 0); } }
        // the debug display: 0 off, then its pages; and what it draws round the car (F3 and F4 while you drive)
        public static readonly string[] DebugNames = { "Off", "Car", "Collisions", "Race", "Frame rate" }, DebugLineNames = { "Off", "Forces", "Solid shapes", "Both" };
        public static int DebugPage { get { return Mathf.Clamp(I("debug", 0), 0, 4); } set { I_("debug", value); } }
        public static readonly string[] ParticleNames = { "Off", "Some", "All" };
        public static int Particles { get { return Mathf.Clamp(I("particles", 2), 0, 2); } set { I_("particles", value); } } // (smoke, dust, sparks, broken bits: RLFx)
        public static int DebugLines { get { return Mathf.Clamp(I("debugLines", 1), 0, 3); } set { I_("debugLines", value); } }
        public static bool VSync { get { return I("vsync", 1) == 1; } set { I_("vsync", value ? 1 : 0); } }
        // the resolution the 3D picture is drawn at, against the screen's (the menus and display stay sharp either way):
        // Auto follows the quality (Low 70%, Medium 85%, High 100%); 125% draws more pixels than the screen has (crisper, slower)
        public static readonly string[] RenderScaleNames = { "Auto", "70%", "85%", "100%", "125%" };
        static readonly float[] RenderScales = { 0f, 0.7f, 0.85f, 1f, 1.25f };
        public static int RenderScale { get { return Mathf.Clamp(I("renderScale", 0), 0, 4); } set { I_("renderScale", value); } }
        public static float RenderScaleFor(int graphics) { int r = RenderScale; return r > 0 ? RenderScales[r] : graphics == 0 ? 0.7f : graphics == 1 ? 0.85f : 1f; }
        public static bool MovingClouds { get { return I("movingClouds", 1) == 1; } set { I_("movingClouds", value ? 1 : 0); } } // (on dry days: a day with rain always has them)
        public static bool MotionBlur { get { return I("motionBlur", 0) == 1; } set { I_("motionBlur", value ? 1 : 0); } } // (High and Ultra)
        public static int MusicVolume { get { return I("music", 7); } set { I_("music", Mathf.Clamp(value, 0, 10)); } } // 0–10
        public static int SoundVolume { get { return I("sound", 8); } set { I_("sound", Mathf.Clamp(value, 0, 10)); } } // 0–10

        // the graphics presets: Low and Medium are meant for a laptop's built-in graphics
        public static readonly string[] GraphicsNames = { "Low", "Medium", "High", "Ultra" };
        public static readonly string[] GraphicsAbout =
        {
            "No shadows or mirrors, plainer ground and trees. The smoothest on a laptop.",
            "Shadows near the car, detailed ground and cars. A good balance on a laptop.",
            "Shadows far out, soft shading in corners, reflections in the paint. For a graphics card.",
            "High, plus drifting 3D cloud, real bumps in the gravel and more grass and trees. For a fast graphics card.",
        };

        public static readonly string[] LevelNames = { "Easy", "Medium", "Hard", "Expert" };
        public static int LapsFor(int option, int fullLaps) { return option == 0 ? 3 : option == 1 ? 5 : option == 2 ? 10 : option == 3 ? Mathf.Max(3, Mathf.RoundToInt(fullLaps / 4f)) : Mathf.Max(3, fullLaps); }
        public static string SessionName(int s) { return s == 1 ? "Hot laps" : s == 2 ? "Time trial" : s == 3 ? "Race" : "Practice"; }

        // the best lap, kept for each circuit and each era of car (time trials and everything else separately)
        public static string BestKey(string slug, int era, bool timeTrial) { return "RaceLimit.best." + slug + "." + era + (timeTrial ? ".tt" : ""); }
        public static float Best(string slug, int era, bool timeTrial) { return PlayerPrefs.GetFloat(BestKey(slug, era, timeTrial), -1); }
        // the best with any car
        public static float BestAny(string slug, out int era)
        {
            float best = -1; era = 0;
            foreach (var e in GameData.Eras) foreach (bool tt in new[] { false, true }) { float t = Best(slug, e.year, tt); if (t > 0 && (best < 0 || t < best)) { best = t; era = e.year; } }
            return best;
        }

        // set when a session is started from the menu (so a scene opened straight in the editor keeps its own settings)
        public static bool FromMenu;

        public static void Apply(RaceCar car)
        {
            if (car == null) return;
            int a = Assists;
            car.abs = a <= 1; car.tractionControl = a <= 1; car.stabilityHelp = a == 0;
            car.autoGears = AutoGears; car.lockUps = LockUps; car.tyres.mode = TyreHeat;
        }

        public static bool MenuAvailable { get { return Application.CanStreamedLevelBeLoaded(MenuScene); } }
    }
}
