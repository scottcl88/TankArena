// Original Windows UI Automation client, restricted to the supplied probe PID.
#include <Windows.h>
#include <UIAutomation.h>
#include <wrl/client.h>
#include <cstdlib>
#include <cwchar>
#include <iostream>

using Microsoft::WRL::ComPtr;
struct OwnedWindow { DWORD pid; HWND handle = nullptr; };
static BOOL CALLBACK locate(HWND window, LPARAM context) {
    auto &owned = *reinterpret_cast<OwnedWindow *>(context);
    DWORD pid = 0;
    GetWindowThreadProcessId(window, &pid);
    wchar_t class_name[80] = {};
    if (pid == owned.pid) GetClassNameW(window, class_name, 80);
    if (pid == owned.pid && std::wcscmp(class_name, L"Engine") == 0 && !GetWindow(window, GW_OWNER)) {
        owned.handle = window;
        return FALSE;
    }
    return TRUE;
}
struct ComLifetime { ~ComLifetime() { CoUninitialize(); } };
int wmain(int argc, wchar_t **argv) {
    if (argc != 2) return 1;
    OwnedWindow owned{static_cast<DWORD>(std::wcstoul(argv[1], nullptr, 10))};
    if (!owned.pid || FAILED(CoInitializeEx(nullptr, COINIT_MULTITHREADED))) return 2;
    ComLifetime lifetime;
    ComPtr<IUIAutomation> automation;
    if (FAILED(CoCreateInstance(__uuidof(CUIAutomation), nullptr, CLSCTX_INPROC_SERVER,
                                IID_PPV_ARGS(&automation)))) return 3;
    VARIANT name;
    VariantInit(&name);
    name.vt = VT_BSTR;
    name.bstrVal = SysAllocString(L"TankArena native accessibility action");
    ComPtr<IUIAutomationCondition> condition;
    const HRESULT result = automation->CreatePropertyCondition(UIA_NamePropertyId, name, &condition);
    VariantClear(&name);
    if (FAILED(result)) return 4;
    for (int attempt = 0; attempt < 80; ++attempt) {
        EnumWindows(locate, reinterpret_cast<LPARAM>(&owned));
        ComPtr<IUIAutomationElement> window, button;
        if (owned.handle && SUCCEEDED(automation->ElementFromHandle(owned.handle, &window)) && window &&
            SUCCEEDED(window->FindFirst(TreeScope_Descendants, condition.Get(), &button)) && button) {
            CONTROLTYPEID role = 0;
            if (FAILED(button->get_CurrentControlType(&role)) || role != UIA_ButtonControlTypeId) return 5;
            ComPtr<IUIAutomationInvokePattern> invoke;
            if (FAILED(button->GetCurrentPatternAs(UIA_InvokePatternId, IID_PPV_ARGS(&invoke))) || !invoke ||
                FAILED(invoke->Invoke())) return 6;
            std::cout << "ACCESSKIT_WINDOWS_UIA_PASS named_button=1 invoke=1\n";
            return 0;
        }
        if (attempt == 20 && window) {
            ComPtr<IUIAutomationCondition> all;
            ComPtr<IUIAutomationElementArray> children;
            automation->CreateTrueCondition(&all);
            if (SUCCEEDED(window->FindAll(TreeScope_Descendants, all.Get(), &children)) && children) {
                int count = 0;
                children->get_Length(&count);
                std::cout << "Owned probe descendants=" << count << "\n";
                for (int index = 0; index < count && index < 30; ++index) {
                    ComPtr<IUIAutomationElement> child;
                    BSTR label = nullptr;
                    if (SUCCEEDED(children->GetElement(index, &child)) && child && SUCCEEDED(child->get_CurrentName(&label))) {
                        std::wcout << L"Owned probe label=" << (label ? label : L"") << L"\n";
                        SysFreeString(label);
                    }
                }
            }
        }
        Sleep(100);
    }
    std::cerr << "Owned accessibility button was not exposed\n";
    return 7;
}
