#if BEPINEX
extern alias GameData;
global using Il2Cppifapp = ifapp;
global using IfceRef0002 = IfceRef0003;
global using IfceRef0004 = IfceRef0005;
global using IfceRef0006 = IfceRef0007;
global using IfceRef0008 = IfceRef0009;
#if LAYER_CANVAS
global using IfceRef0010 = IfceRef0413;
#else
global using IfceRef0010 = IfceRef0011;
#endif
global using IfceRef0012 = GameData::IfceRef0013;
global using Il2CppStr = Str;
global using Il2CppFastText = FastText;
global using Il2CppFMOD = FMOD;
#endif

#if MELONLOADER
global using IFCEFlickNoteV3 = Il2Cpp.FlickNoteV3;
global using IFCEGenericGameplayBackground =
    Il2Cpp.GenericGameplayBackground;
global using IFCEJudgementLineMeshEffect =
    Il2Cpp.JudgementLineMeshEffect;
#elif BEPINEX
global using IFCEFlickNoteV3 = global::FlickNoteV3;
global using IFCEGenericGameplayBackground =
    global::GenericGameplayBackground;
global using IFCEJudgementLineMeshEffect =
    global::JudgementLineMeshEffect;
#endif
