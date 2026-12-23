// SPDX-License-Identifier: GPL-3.0-only
// x64 Explorer adapter. No CLR, file I/O or image decoding inside Explorer.
// Transfer one UTF-16 selection through an anonymous, inherited section.
// Only the section handle is inherited; no photo names enter the command line.
#ifndef _WIN32_WINNT
#define _WIN32_WINNT 0x0601
#endif
#define COBJMACROS
#define UNICODE
#define _UNICODE
#include <windows.h>
#include <ole2.h>
#include <shellapi.h>
#include <shlobj.h>
#include <strsafe.h>

static HINSTANCE module;
static LONG references;
static const CLSID clsid = {0x3025ca60,0x6971,0x4a94,{0xb7,0x0d,0x59,0x13,0xa0,0x37,0x21,0x96}};

BOOL WINAPI DllMain(HINSTANCE dll,DWORD reason,LPVOID reserved){
    if(reason==DLL_PROCESS_ATTACH)module=dll;
    return TRUE;
}

static HRESULT launch(HANDLE map,DWORD chars){
    WCHAR exe[MAX_PATH],cmd[512];
    DWORD n=GetModuleFileNameW(module,exe,MAX_PATH);
    if(!n||n>=MAX_PATH)return E_FAIL;
    while(n && exe[n-1]!=L'\\')--n;
    if(!n||FAILED(StringCchCopyW(exe+n,MAX_PATH-n,L"JPEGli.exe")))return E_FAIL;
    if(FAILED(StringCchPrintfW(cmd,512,L"\"%s\" --selection %llu %lu",exe,(unsigned long long)(ULONG_PTR)map,chars)))return E_FAIL;
    SIZE_T size=0;
    InitializeProcThreadAttributeList(NULL,1,0,&size);
    STARTUPINFOEXW si={0};
    si.StartupInfo.cb=sizeof(si);
    si.lpAttributeList=HeapAlloc(GetProcessHeap(),0,size);
    if(!si.lpAttributeList)return E_OUTOFMEMORY;
    HRESULT hr=E_FAIL;
    if(InitializeProcThreadAttributeList(si.lpAttributeList,1,0,&size)){
        if(UpdateProcThreadAttribute(si.lpAttributeList,0,PROC_THREAD_ATTRIBUTE_HANDLE_LIST,&map,sizeof(map),NULL,NULL)){
            PROCESS_INFORMATION pi={0};
            if(CreateProcessW(exe,cmd,NULL,NULL,TRUE,EXTENDED_STARTUPINFO_PRESENT,NULL,NULL,&si.StartupInfo,&pi)){
                CloseHandle(pi.hThread);CloseHandle(pi.hProcess);hr=S_OK;
            }else hr=HRESULT_FROM_WIN32(GetLastError());
        }
        DeleteProcThreadAttributeList(si.lpAttributeList);
    }
    HeapFree(GetProcessHeap(),0,si.lpAttributeList);
    return hr;
}

static HRESULT selection(HDROP files){
    UINT count=DragQueryFileW(files,0xffffffff,NULL,0);
    if(!count||count>100000)return E_INVALIDARG;
    DWORD length=0;
    for(UINT i=0;i<count;i++){
        UINT n=DragQueryFileW(files,i,NULL,0);
        if(!n||n>32767||length+n+1>16777216)return E_INVALIDARG;
        length+=n+1;
    }
    SECURITY_ATTRIBUTES sa={sizeof(sa),NULL,TRUE};
    HANDLE map=CreateFileMappingW(INVALID_HANDLE_VALUE,&sa,PAGE_READWRITE,0,length*sizeof(WCHAR),NULL);
    if(!map)return HRESULT_FROM_WIN32(GetLastError());
    WCHAR *data=MapViewOfFile(map,FILE_MAP_WRITE,0,0,0);
    HRESULT hr=E_FAIL;
    if(data){
        DWORD pos=0;
        for(UINT i=0;i<count;i++){
            if(pos>=length)break;
            UINT n=DragQueryFileW(files,i,data+pos,length-pos);
            if(!n||n>=length-pos)break;
            pos+=n+1;
        }
        UnmapViewOfFile(data);
        if(pos==length)hr=launch(map,length);
    }
    CloseHandle(map);
    return hr;
}

// Both COM objects are stateless singletons. The reference count protects
// the module lifetime. All per-invocation data is on the caller's stack.
static ULONG WINAPI addDrop(IDropTarget *self){return InterlockedIncrement(&references);}
static ULONG WINAPI releaseDrop(IDropTarget *self){return InterlockedDecrement(&references);}
static HRESULT WINAPI queryDrop(IDropTarget *self,REFIID iid,void **out){
    if(!out)return E_POINTER;
    *out=NULL;
    if(!IsEqualIID(iid,&IID_IUnknown)&&!IsEqualIID(iid,&IID_IDropTarget))return E_NOINTERFACE;
    *out=self;addDrop(self);return S_OK;
}
static HRESULT WINAPI dragOver(IDropTarget *self,DWORD keys,POINTL p,DWORD *effect){
    if(!effect)return E_POINTER;
    *effect&=DROPEFFECT_COPY;return S_OK;
}
static HRESULT WINAPI dragEnter(IDropTarget *self,IDataObject *data,DWORD keys,POINTL p,DWORD *effect){
    return dragOver(self,keys,p,effect);
}
static HRESULT WINAPI dragLeave(IDropTarget *self){return S_OK;}
static HRESULT WINAPI drop(IDropTarget *self,IDataObject *data,DWORD keys,POINTL p,DWORD *effect){
    if(!effect||!data)return E_POINTER;
    *effect=DROPEFFECT_NONE;
    FORMATETC type={CF_HDROP,NULL,DVASPECT_CONTENT,-1,TYMED_HGLOBAL};
    STGMEDIUM medium={0};
    HRESULT hr=IDataObject_GetData(data,&type,&medium);
    if(SUCCEEDED(hr)){
        hr=medium.tymed==TYMED_HGLOBAL?selection((HDROP)medium.hGlobal):DV_E_TYMED;
        ReleaseStgMedium(&medium);
        if(SUCCEEDED(hr))*effect=DROPEFFECT_COPY;
    }
    return hr;
}
static IDropTargetVtbl dropTable={queryDrop,addDrop,releaseDrop,dragEnter,dragOver,dragLeave,drop};
static IDropTarget target={&dropTable};
static ULONG WINAPI addFactory(IClassFactory *self){return InterlockedIncrement(&references);}
static ULONG WINAPI releaseFactory(IClassFactory *self){return InterlockedDecrement(&references);}
static HRESULT WINAPI queryFactory(IClassFactory *self,REFIID iid,void **out){
    if(!out)return E_POINTER;
    *out=NULL;
    if(!IsEqualIID(iid,&IID_IUnknown)&&!IsEqualIID(iid,&IID_IClassFactory))return E_NOINTERFACE;
    *out=self;addFactory(self);return S_OK;
}
static HRESULT WINAPI create(IClassFactory *self,IUnknown *outer,REFIID iid,void **out){
    if(outer)return CLASS_E_NOAGGREGATION;
    return queryDrop(&target,iid,out);
}
static HRESULT WINAPI lockServer(IClassFactory *self,BOOL lock){
    if(lock)addFactory(self);else releaseFactory(self);
    return S_OK;
}
static IClassFactoryVtbl factoryTable={queryFactory,addFactory,releaseFactory,create,lockServer};
static IClassFactory factory={&factoryTable};
__declspec(dllexport) HRESULT WINAPI DllGetClassObject(REFCLSID id,REFIID iid,void **out){
    if(!IsEqualCLSID(id,&clsid))return CLASS_E_CLASSNOTAVAILABLE;
    return queryFactory(&factory,iid,out);
}
__declspec(dllexport) HRESULT WINAPI DllCanUnloadNow(void){
    return InterlockedCompareExchange(&references,0,0)==0?S_OK:S_FALSE;
}
