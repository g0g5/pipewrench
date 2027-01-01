// Renders pwmv reference images through the official SDK 2013 SP x86 runtime. Local use only.
#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <windows.h>
#include <stdio.h>
#include "tier0/icommandline.h"
#include "tier1/tier1.h"
#include "tier1/convar.h"
#include "tier2/tier2.h"
#include "tier3/tier3.h"
#include "tier3/mdlutils.h"
#include "vstdlib/cvar.h"
#include "appframework/IAppSystemGroup.h"
#include "filesystem.h"
#include "filesystem_init.h"
#include "materialsystem/imaterialsystem.h"
#include "materialsystem/materialsystem_config.h"
#include "materialsystem/imaterial.h"
#include "materialsystem/imaterialproxyfactory.h"
#include "materialsystem/imaterialvar.h"
#include "materialsystem/itexture.h"
#include "istudiorender.h"
#include "mathlib/vmatrix.h"
#include "tier0/memdbgon.h"

static_assert(sizeof(void*) == 4, "Requires SP x86 libraries and runtime");
constexpr int Size = 512;
static HWND window;
static ITexture* target;

// Keep these callbacks on the same IMDLCache as CMDL. Only used while locked.
// The samples have canonical header names relative to models/.
class ModelRef {
public:
    MDLHandle_t handle;
    explicit ModelRef(const char* name) : handle(mdlcache->FindMDL(name)) {}
    explicit ModelRef(const studiohdr_t* hdr) {
        char path[MAX_PATH];
        sprintf_s(path, "models/%s", hdr->name);
        handle = mdlcache->FindMDL(path);
    }
    ModelRef(const ModelRef&) = delete;
    ModelRef& operator=(const ModelRef&) = delete;
    ~ModelRef() {
        if (handle != MDLHANDLE_INVALID) mdlcache->Release(handle);
    }
};

virtualmodel_t* studiohdr_t::GetVirtualModel() const {
    return numincludemodels ? mdlcache->GetVirtualModel(ModelRef(this).handle) : nullptr;
}

const studiohdr_t* virtualgroup_t::GetStudioHdr() const {
    return mdlcache->GetStudioHdr(static_cast<MDLHandle_t>(reinterpret_cast<uintptr_t>(cache)));
}

byte* studiohdr_t::GetAnimBlock(int block) const {
    return mdlcache->GetAnimBlock(ModelRef(this).handle, block);
}

int studiohdr_t::GetAutoplayList(unsigned short** out) const {
    return mdlcache->GetAutoplayList(ModelRef(this).handle, out);
}

const studiohdr_t* studiohdr_t::FindModel(void** cache, const char* name) const {
    ModelRef ref(name);
    if (ref.handle == MDLHANDLE_INVALID) return nullptr;
    *cache = reinterpret_cast<void*>(static_cast<uintptr_t>(ref.handle));
    return mdlcache->GetStudioHdr(ref.handle);
}

static void SetScene(IMatRenderContext* rc, float distance, float height) {
    rc->Viewport(0, 0, Size, Size);
    rc->ClearColor4ub(28, 44, 68, 255);
    rc->ClearBuffers(true, true);
    rc->MatrixMode(MATERIAL_PROJECTION);
    rc->LoadIdentity();
    rc->PerspectiveX(40, 1, 1, 2000);

    Vector forward, right, up;
    AngleVectors(QAngle(10, 180, 0), &forward, &right, &up);
    Vector camera = Vector(0, 0, height) - forward * distance;
    VMatrix view;
    view.Identity();
    for (int i = 0; i < 3; ++i) {
        view[0][i] = right[i];
        view[1][i] = up[i];
        view[2][i] = -forward[i];
    }
    view[0][3] = -DotProduct(camera, right);
    view[1][3] = -DotProduct(camera, up);
    view[2][3] = DotProduct(camera, forward);
    rc->MatrixMode(MATERIAL_VIEW);
    rc->LoadMatrix(view);
    rc->MatrixMode(MATERIAL_MODEL);
    rc->LoadIdentity();
    g_pStudioRender->SetViewState(camera, right, up, forward);

    Vector4D ambient[6];
    for (auto& side : ambient) side.Init(.42f, .42f, .42f, 1);
    LightDesc_t light;
    light.InitDirectional(Vector(-.6f, .48f, -.64f), Vector(1, .95f, .9f));
    g_pStudioRender->SetAmbientLightColors(ambient);
    g_pStudioRender->SetLocalLights(1, &light);
    rc->SetAmbientLightCube(ambient);
    rc->SetLight(0, light);
}

static bool Frame(CMDL& mdl, const char* tag, float distance, float height, float yaw, float time) {
    MSG msg;
    while (PeekMessage(&msg, nullptr, 0, 0, PM_REMOVE)) {
        TranslateMessage(&msg);
        DispatchMessage(&msg);
    }
    auto m = g_pMaterialSystem;
    m->SetView(window);
    m->BeginFrame(0);
    g_pStudioRender->BeginFrame();
    static byte rgb[Size * Size * 3];
    memset(rgb, 17, sizeof(rgb)); // ReadPixels has no return value.
    {
        CMatRenderContextPtr rc(m);
        if (target) rc->PushRenderTargetAndViewport(target);
        SetScene(rc, distance, height);
        matrix3x4_t root;
        AngleMatrix(QAngle(0, yaw, 0), root);
        mdl.m_flTime = time;
        printf("draw %s seq=%d skin=%d t=%.2f yaw=%.1f visible=%d\n",
               tag, mdl.m_nSequence, mdl.m_nSkin, time, yaw, IsWindowVisible(window));
        mdl.Draw(root);
        rc->Flush(true);
        rc->ReadPixels(0, 0, Size, Size, rgb, IMAGE_FORMAT_RGB888);
        if (target) rc->PopRenderTargetAndViewport();
    }
    g_pStudioRender->EndFrame();
    m->EndFrame();
    m->SwapBuffers();

    printf("corner %u %u %u\n", rgb[0], rgb[1], rgb[2]);
    if (rgb[0] != 28 || rgb[1] != 44 || rgb[2] != 68) {
        puts("Unexpected clear color or unwritten readback buffer");
        return false;
    }
    char path[64];
    sprintf_s(path, "%s.rgb", tag);
    FILE* out = fopen(path, "wb");
    if (!out) return false;
    bool ok = fwrite(rgb, 1, sizeof(rgb), out) == sizeof(rgb);
    return fclose(out) == 0 && ok;
}

static bool CheckMaterials(const studioloddata_t& lod) {
    if (!lod.ppMaterials || !lod.numMaterials) return false;
    for (int i = 0; i < lod.numMaterials; ++i) {
        auto mat = lod.ppMaterials[i];
        if (!mat || mat->IsErrorMaterial()) return false;
        bool found = false;
        auto var = mat->FindVar("$basetexture", &found, false);
        auto tex = found ? var->GetTextureValue() : nullptr;
        printf("material=%s shader=%s base=%s error=%d\n", mat->GetName(),
               mat->GetShaderName(), tex ? tex->GetName() : "-", !tex || tex->IsError());
        if (!tex || tex->IsError() || stricmp(mat->GetShaderName(), "VertexLitGeneric")) return false;
    }
    return true;
}

enum class Sample { Bench, Cone, Soldier };

static bool DrawSample(const char* name, Sample sample) {
    printf("model %s\n", name);
    ModelRef ref(name);
    auto h = ref.handle;
    if (h == MDLHANDLE_INVALID) return false;
    auto hdr = mdlcache->GetStudioHdr(h);
    if (!hdr || mdlcache->IsErrorModel(h)) return false;
    auto hw = mdlcache->GetHardwareData(h);
    if (!hw || !hw->m_pLODs || hw->m_RootLOD < 0 || hw->m_RootLOD >= hw->m_NumLODs) return false;
    printf("header=%s v%d static=%d bones=%d incl=%d seqs=%d skins=%d lods=%d\n",
           hdr->name, hdr->version, !!(hdr->flags & STUDIOHDR_FLAGS_STATIC_PROP),
           hdr->numbones, hdr->numincludemodels, hdr->GetNumSeq(), hdr->numskinfamilies, hw->m_NumLODs);
    if (!CheckMaterials(hw->m_pLODs[hw->m_RootLOD])) return false;

    CMDL mdl;
    mdl.SetMDL(h);
    mdl.m_nLOD = hw->m_RootLOD;
    mdl.m_nSequence = mdl.m_nSkin = 0;
    mdl.m_flPlaybackRate = 30;
    if (sample == Sample::Bench) {
        return Frame(mdl, "cold", 128, 0, 30, 0) &&
               Frame(mdl, "bench", 128, 0, 30, 0) &&
               Frame(mdl, "rotate", 128, 0, -30, 0) &&
               Frame(mdl, "bench2", 128, 0, 30, 0);
    }
    if (sample == Sample::Cone) return Frame(mdl, "cone", 56, 0, 0, 0);

    if (hdr->GetNumSeq() <= 7 || stricmp(hdr->pSeqdesc(7).pszLabel(), "cower") ||
        hdr->numskinfamilies < 2) return false;
    if (!Frame(mdl, "ragdoll", 133, 36, 0, 0)) return false;
    mdl.m_nSequence = 7;
    if (!Frame(mdl, "actor", 125, 36, 22, 0) || !Frame(mdl, "move", 125, 36, 22, .35f)) return false;
    mdl.m_nSkin = 1;
    if (!Frame(mdl, "skin", 125, 36, 22, 0)) return false;
    mdl.m_nSkin = 0;
    return Frame(mdl, "actor2", 125, 36, 22, 0);
}

static bool RejectMissingModel() {
    ModelRef ref("models/pwmv_missing_6971.mdl");
    if (ref.handle == MDLHANDLE_INVALID) return true;
    mdlcache->GetStudioHdr(ref.handle);
    bool error = mdlcache->IsErrorModel(ref.handle);
    printf("missing handle=%u IsErrorModel=%d\n", ref.handle, error);
    return error;
}

static bool Render() {
    StudioRenderConfig_t sc = {};
    sc.drawEntities = 1;
    sc.bEyes = sc.bTeeth = sc.bFlex = true;
    g_pStudioRender->UpdateConfig(sc);
    for (auto type : {MDLCACHE_STUDIOHDR, MDLCACHE_STUDIOHWDATA, MDLCACHE_VERTEXES, MDLCACHE_ANIMBLOCK})
        mdlcache->SetAsyncLoad(type, false);

    auto m = g_pMaterialSystem;
    if (!CommandLine()->FindParm("-back")) {
        m->BeginRenderTargetAllocation();
        target = m->CreateNamedRenderTargetTextureEx2("_rt_pwmv", Size, Size,
            RT_SIZE_NO_CHANGE, m->GetBackBufferFormat(), MATERIAL_RT_DEPTH_SEPARATE);
        if (target) target->IncrementReferenceCount();
        m->EndRenderTargetAllocation();
    }
    bool ready = !target ? CommandLine()->FindParm("-back") != 0 :
        !target->IsError() && target->GetActualWidth() == Size && target->GetActualHeight() == Size;
    mdlcache->BeginLock();
    bool ok = ready && DrawSample("models/props_c17/bench01a.mdl", Sample::Bench)
        && DrawSample("models/props_junk/trafficcone001a.mdl", Sample::Cone)
        && DrawSample("models/combine_soldier.mdl", Sample::Soldier)
        && RejectMissingModel();
    mdlcache->EndLock();
    if (target) target->DecrementReferenceCount();
    return ok;
}

static void LogModules() {
    for (auto name : {"tier0", "vstdlib", "filesystem_stdio", "materialsystem", "studiorender",
                      "datacache", "vphysics", "shaderapidx9", "stdshader_dx9", "stdshader_dbg",
                      "shaderapiempty", "engine", "client", "server", "soundsystem", "soundemittersystem"}) {
        char path[MAX_PATH] = {};
        auto module = GetModuleHandleA(name);
        if (module && GetModuleFileNameA(module, path, MAX_PATH)) puts(path);
    }
}

class NullProxies : public IMaterialProxyFactory {
    IMaterialProxy* CreateProxy(const char* name) override {
        printf("unsupported proxy=%s\n", name);
        return nullptr;
    }
    void DeleteProxy(IMaterialProxy*) override {}
};

class Probe : public CAppSystemGroup {
    NullProxies proxies;

    bool Create() override {
        if (!AddSystem(LoadModule(VStdLib_GetICVarFactory()), "VEngineCvar004")) return false;
        AppSystemInfo_t systems[] = {
            {"filesystem_stdio.dll", "VFileSystem022"},
            {"materialsystem.dll", "VMaterialSystem080"},
            {"studiorender.dll", "VStudioRender025"},
            {"vphysics.dll", "VPhysics031"},
            {"datacache.dll", "VDataCache003"},
            {"datacache.dll", "MDLCache004"},
            {"datacache.dll", "VStudioDataCache005"},
        };
        for (auto& s : systems) {
            printf("add %s %s\n", s.m_pModuleName, s.m_pInterfaceName);
            if (!AddSystem(LoadModule(s.m_pModuleName), s.m_pInterfaceName)) return false;
        }
        auto mat = static_cast<IMaterialSystem*>(FindSystem("VMaterialSystem080"));
        if (!mat) return false;
        mat->SetShaderAPI("shaderapidx9.dll");
        return true;
    }

    bool PreInit() override {
        auto factory = GetFactory();
        ConnectTier1Libraries(&factory, 1);
        ConnectTier2Libraries(&factory, 1);
        ConnectTier3Libraries(&factory, 1);
        ConVar_Register(0);
        if (!g_pFullFileSystem || !g_pMaterialSystem || !g_pStudioRender || !mdlcache) return false;
        FileSystem_SetErrorMode(FS_ERRORMODE_NONE);
        FileSystem_UseVProjectBinDir(true);
        CFSSearchPathsInit paths;
        paths.m_pDirectoryName = getenv("VProject");
        paths.m_pFileSystem = g_pFullFileSystem;
        if (FileSystem_SetBasePaths(g_pFullFileSystem) != FS_OK || FileSystem_LoadSearchPaths(paths) != FS_OK) {
            puts(FileSystem_GetLastErrorString());
            return false;
        }
        for (auto id : {"GAME", "GAMEBIN", "EXECUTABLE_PATH", "PLATFORM"}) {
            char buf[8192] = {};
            g_pFullFileSystem->GetSearchPath(id, true, buf, sizeof(buf));
            printf("%s=%s\n", id, buf);
        }
        int flags = CommandLine()->FindParm("-noalloc") ? 0 : MATERIAL_INIT_ALLOCATE_FULLSCREEN_TEXTURE;
        printf("adapter flags=%d\n", flags);
        g_pMaterialSystem->SetAdapter(0, flags);
        return true;
    }

    bool InitDevice() {
        auto m = g_pMaterialSystem;
        m->SetMaterialProxyFactory(&proxies);
        auto config = m->GetCurrentConfigForVideoCard();
        config.m_VideoMode.m_Width = config.m_VideoMode.m_Height = Size;
        config.SetFlag(MATSYS_VIDCFG_FLAGS_WINDOWED, true);
        config.SetFlag(MATSYS_VIDCFG_FLAGS_NO_WAIT_FOR_VSYNC, true);
        config.m_nAASamples = config.m_nAAQuality = 0;
        window = CreateWindowExA(WS_EX_NOACTIVATE, "STATIC", "pwmv-test", WS_POPUP,
            0, 0, Size, Size, nullptr, nullptr, GetModuleHandleA(nullptr), nullptr);
        if (!window || !m->SetMode(window, config)) return false;
        m->OverrideConfig(config, false);
        m->SetThreadMode(MATERIAL_SINGLE_THREADED);
        MaterialAdapterInfo_t info = {};
        m->GetDisplayAdapterInfo(m->GetCurrentAdapter(), info);
        printf("device=%s %x:%x dx=%d\n", info.m_pDriverName, info.m_VendorID,
               info.m_DeviceID, m->GetCurrentConfigForVideoCard().dxSupportLevel);
        LogModules();
        return true;
    }

    int Main() override {
        auto m = g_pMaterialSystem;
        int count = m->GetDisplayAdapterCount();
        printf("adapters=%d\n", count);
        if (!count) return 9; // ModInit crashed in Windows session 0 without an adapter.
        m->ModInit();
        int result = !InitDevice() ? 2 : Render() ? 0 : 3;
        m->ModShutdown();
        return result;
    }

    void PostShutdown() override {
        ConVar_Unregister();
        DisconnectTier3Libraries();
        DisconnectTier2Libraries();
        DisconnectTier1Libraries();
    }

    void Destroy() override {
        if (window) DestroyWindow(window);
    }
};

static SpewRetval_t Log(SpewType_t type, const char* message) {
    printf("sdk[%d] %s", type, message);
    return type == SPEW_ERROR ? SPEW_ABORT : SPEW_CONTINUE;
}

int main(int argc, char** argv) {
    setvbuf(stdout, nullptr, _IONBF, 0);
    SetErrorMode(SEM_NOGPFAULTERRORBOX | SEM_FAILCRITICALERRORS);
    if (!getenv("VProject") || !getenv("GAMEBIN") || !SetDllDirectoryA(getenv("GAMEBIN"))) return 1;
    DWORD session;
    if (ProcessIdToSessionId(GetCurrentProcessId(), &session)) printf("session=%lu\n", session);
    CommandLine()->CreateCmdLine(argc, argv);
    SpewOutputFunc(Log);
    MathLib_Init(2.2f, 2.2f, 0, 2);
    Probe probe;
    int result = probe.Run();
    printf("exit=%d stage=%d\n", result, probe.GetErrorStage());
    return probe.GetErrorStage() == CAppSystemGroup::NONE ? result : 1;
}
