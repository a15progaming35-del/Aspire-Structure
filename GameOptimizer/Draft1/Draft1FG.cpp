// =============================================================================
//  Draft1FG.asi  —  DLSS-G Frame Generation for FiveM / GTA V
//  Phase 1: Load Streamline interposer, init DLSS-G, hook swap chain creation
//
//  FiveM confirmed D3D11 (sl::RenderAPI::eD3D11) via GTAVUpscaler log.
//
//  File layout in FiveM plugins\mods\:
//    Draft1FG.asi              <- this binary
//    Streamline\
//      sl.interposer.dll
//      sl.common.dll
//      sl.dlss_g.dll
//      sl.reflex.dll
//      nvngx_dlssg.dll
// =============================================================================

#define WIN32_LEAN_AND_MEAN
#define INITGUID
#include <Windows.h>
#include <dxgi1_2.h>
#include <d3d11.h>
#include <cstdint>
#include <string>
#include <fstream>

// ── Minimal Streamline public API (inlined from sl.h / sl_dlss_g.h) ──────────
namespace sl
{
    constexpr uint32_t kFeatureDLSS_G = 1000;

    // SDK version encoding: major<<48 | minor<<32 | patch<<16  (DLL is 2.0.1)
    constexpr uint64_t kSDKVersion = ((uint64_t)2 << 48) | ((uint64_t)0 << 32) | ((uint64_t)1 << 16);

    enum class Result : int32_t
    {
        eOk                      =  0,
        eErrorNotSupported       = -1,
        eErrorInvalidParameter   = -2,
        eErrorNotInitialized     = -3,
        eErrorNoSupportedAdapter = -4,
    };

    enum class LogLevel { eOff = 0, eDefault = 1, eVerbose = 2 };

    struct Preferences
    {
        uint32_t        flags              = 0;
        const wchar_t** pathsToPlugins     = nullptr;
        uint32_t        numPathsToPlugins  = 0;
        const uint32_t* featuresToLoad     = nullptr;
        uint32_t        numFeaturesToLoad  = 0;
        uint64_t        applicationId      = 0;
        LogLevel        logLevel           = LogLevel::eOff;
        void*           logMessageCallback = nullptr;
        bool            showConsole        = false;
        bool            skipWarnings       = false;
    };
}

using PFN_slInit               = sl::Result(*)(const sl::Preferences&, uint64_t);
using PFN_slShutdown           = sl::Result(*)();
using PFN_slIsFeatureSupported = sl::Result(*)(uint32_t featureId, const void* adapterInfo);
using PFN_slSetFeatureLoaded   = sl::Result(*)(uint32_t featureId, bool loaded);

// ── Globals ──────────────────────────────────────────────────────────────────
static HMODULE g_hSL             = nullptr;
static bool    g_slInited        = false;
static bool    g_dlssgAvailable  = false;

static PFN_slInit               g_slInit               = nullptr;
static PFN_slShutdown           g_slShutdown           = nullptr;
static PFN_slIsFeatureSupported g_slIsFeatureSupported = nullptr;
static PFN_slSetFeatureLoaded   g_slSetFeatureLoaded   = nullptr;

static std::ofstream g_log;

// ── VTable hook: IDXGIFactory2::CreateSwapChainForHwnd (slot 15) ─────────────
//   IDXGIUnknown[0..2]  IUnknown(3) IDXGIObject(4..7) IDXGIFactory(8..13)
//   IDXGIFactory1(14..15) IDXGIFactory2: IsWindowedStereoEnabled=16,
//   CreateSwapChainForHwnd=17 ...
//   Actual offsets verified against dxgi.h vtable layout:
//     IUnknown:       0 QueryInterface, 1 AddRef, 2 Release
//     IDXGIObject:    3 SetPrivateData, 4 SetPrivateDataInterface, 5 GetPrivateData, 6 GetParent
//     IDXGIFactory:   7 EnumAdapters, 8 MakeWindowAssociation, 9 GetWindowAssociation,
//                    10 CreateSwapChain, 11 CreateSoftwareAdapter
//     IDXGIFactory1: 12 EnumAdapters1, 13 IsCurrent
//     IDXGIFactory2: 14 IsWindowedStereoEnabled, 15 CreateSwapChainForHwnd
//                    16 CreateSwapChainForCoreWindow, 17 GetCreationTime
//                    18 CreateSwapChainForComposition

using PFN_CreateSCFH = HRESULT(STDMETHODCALLTYPE*)(
    IDXGIFactory2*,
    IUnknown*,
    HWND,
    const DXGI_SWAP_CHAIN_DESC1*,
    const DXGI_SWAP_CHAIN_FULLSCREEN_DESC*,
    IDXGIOutput*,
    IDXGISwapChain1**);

static PFN_CreateSCFH g_origCreateSCFH = nullptr;

static HRESULT STDMETHODCALLTYPE Hook_CreateSwapChainForHwnd(
    IDXGIFactory2*                        pFac,
    IUnknown*                             pDevice,
    HWND                                  hWnd,
    const DXGI_SWAP_CHAIN_DESC1*          pDesc,
    const DXGI_SWAP_CHAIN_FULLSCREEN_DESC* pFSDesc,
    IDXGIOutput*                          pRestrict,
    IDXGISwapChain1**                     ppSwapChain)
{
    HRESULT hr = g_origCreateSCFH(pFac, pDevice, hWnd, pDesc, pFSDesc, pRestrict, ppSwapChain);

    if (g_log.is_open())
    {
        g_log << "[Draft1FG] Chain 1 intercept fired — hr=0x" << std::hex << hr
              << "  " << std::dec << (pDesc ? pDesc->Width : 0)
              << "x" << (pDesc ? pDesc->Height : 0)
              << "  fmt=" << (pDesc ? pDesc->Format : 0)
              << "  bufs=" << (pDesc ? pDesc->BufferCount : 0) << "\n";
        g_log.flush();
    }

    // Phase 2 will call slSetTag + slEvaluateFeature here once we have
    // the D3D11 device and per-frame resources.

    return hr;
}

static void HookFactory(IDXGIFactory2* pFac)
{
    if (g_origCreateSCFH) return;

    void** vt = *reinterpret_cast<void***>(pFac);
    g_origCreateSCFH = reinterpret_cast<PFN_CreateSCFH>(vt[15]);

    DWORD old = 0;
    VirtualProtect(&vt[15], sizeof(void*), PAGE_EXECUTE_READWRITE, &old);
    vt[15] = reinterpret_cast<void*>(Hook_CreateSwapChainForHwnd);
    VirtualProtect(&vt[15], sizeof(void*), old, &old);

    if (g_log.is_open())
        g_log << "[Draft1FG] Patched IDXGIFactory2 vtable slot 15 (CreateSwapChainForHwnd)\n";
}

// ── Helper: module directory ─────────────────────────────────────────────────
static std::string GetModuleDir()
{
    char buf[MAX_PATH] = {};
    HMODULE hSelf = nullptr;
    GetModuleHandleExA(
        GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS,
        reinterpret_cast<LPCSTR>(&GetModuleDir), &hSelf);
    GetModuleFileNameA(hSelf, buf, MAX_PATH);
    std::string s(buf);
    auto sep = s.rfind('\\');
    return (sep != std::string::npos) ? s.substr(0, sep + 1) : ".\\";
}

// ── Init thread ──────────────────────────────────────────────────────────────
static DWORD WINAPI InitThread(LPVOID)
{
    // Must call slInit before any D3D/DXGI API is invoked by the game
    Sleep(0);

    std::string dir = GetModuleDir();
    g_log.open(dir + "Draft1FG.log");
    g_log << "[Draft1FG] Build: " __DATE__ " " __TIME__ "\n";
    g_log << "[Draft1FG] Dir:   " << dir << "\n";

    // ── Load sl.interposer.dll ────────────────────────────────────────────
    std::string slPath = dir + "Streamline\\sl.interposer.dll";
    g_hSL = LoadLibraryA(slPath.c_str());
    if (!g_hSL)
    {
        g_log << "[Draft1FG] ERROR: could not load sl.interposer.dll from:\n"
              << "           " << slPath << "\n"
              << "           Copy Streamline DLLs via the Forge Core installer.\n";
        g_log.flush();
        return 1;
    }
    g_log << "[Draft1FG] Loaded sl.interposer.dll  hModule=0x" << std::hex << (uintptr_t)g_hSL << "\n";

    // Check if Windows gave us the same module GTAVUpscaler already loaded
    HMODULE hExisting = GetModuleHandleA("sl.interposer.dll");
    g_log << "[Draft1FG] GetModuleHandle(sl.interposer.dll)=0x" << std::hex << (uintptr_t)hExisting
          << (hExisting == g_hSL ? "  [SAME — sharing GTAVUpscaler instance]" : "  [different]") << "\n";
    g_log << std::dec;

    g_slInit               = (PFN_slInit)              GetProcAddress(g_hSL, "slInit");
    g_slShutdown           = (PFN_slShutdown)          GetProcAddress(g_hSL, "slShutdown");
    g_slIsFeatureSupported = (PFN_slIsFeatureSupported)GetProcAddress(g_hSL, "slIsFeatureSupported");
    g_slSetFeatureLoaded   = (PFN_slSetFeatureLoaded)  GetProcAddress(g_hSL, "slSetFeatureLoaded");

    if (!g_slInit)
    {
        g_log << "[Draft1FG] ERROR: slInit export not found\n";
        g_log.flush();
        return 1;
    }

    // ── slInit ───────────────────────────────────────────────────────────
    std::wstring slDirW(dir.begin(), dir.end());
    slDirW += L"Streamline";
    const wchar_t* pluginPaths[] = { slDirW.c_str() };

    uint32_t features[] = { sl::kFeatureDLSS_G };

    sl::Preferences pref    = {};
    pref.pathsToPlugins     = pluginPaths;
    pref.numPathsToPlugins  = 1;
    pref.featuresToLoad     = features;
    pref.numFeaturesToLoad  = 1;
    pref.applicationId      = 0x4A17B9B0; // Forge DLSS-G
    pref.logLevel           = sl::LogLevel::eDefault;

    sl::Result r = g_slInit(pref, sl::kSDKVersion);
    g_log << "[Draft1FG] slInit -> " << (int)r
          << (r == sl::Result::eOk ? " [OK]" : " [FAIL — check SDK version match]") << "\n";

    if (r != sl::Result::eOk)
    {
        g_log.flush();
        return 1;
    }

    g_slInited = true;

    // ── Check DLSS-G support ─────────────────────────────────────────────
    if (g_slIsFeatureSupported)
    {
        sl::Result sup = g_slIsFeatureSupported(sl::kFeatureDLSS_G, nullptr);
        g_dlssgAvailable = (sup == sl::Result::eOk);
        g_log << "[Draft1FG] DLSS-G supported: " << (g_dlssgAvailable ? "YES" : "NO")
              << " (" << (int)sup << ")\n";
    }

    // ── Hook IDXGIFactory2::CreateSwapChainForHwnd ───────────────────────
    // Create a temporary factory just to grab the vtable pointer.
    // sl.interposer.dll has already hooked CreateDXGIFactory2, so we get a
    // Streamline proxy factory. Patching its vtable[15] intercepts Chain 1
    // for our Phase 1 logging and Phase 2 frame tagging.
    // CreateDXGIFactory1 is universally available; QI up to IDXGIFactory2
    IDXGIFactory1* pFac1 = nullptr;
    HRESULT hr = CreateDXGIFactory1(IID_IDXGIFactory1, (void**)&pFac1);
    IDXGIFactory2* pFac = nullptr;
    if (SUCCEEDED(hr) && pFac1)
    {
        pFac1->QueryInterface(IID_IDXGIFactory2, (void**)&pFac);
        pFac1->Release();
    }
    if (pFac)
    {
        HookFactory(pFac);
        pFac->Release();
    }
    else
    {
        g_log << "[Draft1FG] IDXGIFactory2 not available hr=0x" << std::hex << hr << "\n";
    }

    g_log << "[Draft1FG] Phase 1 init complete\n";
    g_log.flush();
    return 0;
}

// ── DllMain ──────────────────────────────────────────────────────────────────
BOOL APIENTRY DllMain(HMODULE hModule, DWORD reason, LPVOID)
{
    switch (reason)
    {
    case DLL_PROCESS_ATTACH:
        DisableThreadLibraryCalls(hModule);
        CreateThread(nullptr, 0, InitThread, nullptr, 0, nullptr);
        break;

    case DLL_PROCESS_DETACH:
        if (g_slShutdown) g_slShutdown();
        if (g_hSL) FreeLibrary(g_hSL);
        if (g_log.is_open()) { g_log << "[Draft1FG] Unloaded\n"; g_log.close(); }
        break;
    }
    return TRUE;
}
