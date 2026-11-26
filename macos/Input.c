#if __has_include(<CoreGraphics/CoreGraphics.h>)
#include <CoreFoundation/CoreFoundation.h>
#include <CoreGraphics/CoreGraphics.h>
#else
// These declarations also allow a cross-build with framework stubs and no SDK headers.
typedef const void *CFAllocatorRef;
typedef const void *CFRunLoopMode;
typedef struct __CFMachPort *CFMachPortRef;
typedef struct __CFRunLoop *CFRunLoopRef;
typedef struct __CFRunLoopSource *CFRunLoopSourceRef;
typedef struct __CGEventTapProxy *CGEventTapProxy;
typedef struct __CGEvent *CGEventRef;
typedef unsigned int CGEventType;
typedef unsigned long long CGEventMask;
typedef CGEventRef (*CGEventTapCallBack)(CGEventTapProxy, CGEventType, CGEventRef, void *);

enum {
    kCGSessionEventTap = 1,
    kCGHeadInsertEventTap = 0,
    kCGEventTapOptionListenOnly = 1,
    kCGEventLeftMouseDown = 1,
    kCGEventRightMouseDown = 3,
    kCGEventKeyDown = 10,
    kCGEventScrollWheel = 22,
    kCGEventOtherMouseDown = 25
};

#define kCGEventTapDisabledByTimeout 0xfffffffeU
#define CGEventMaskBit(type) (1ULL << (type))
extern const CFRunLoopMode kCFRunLoopCommonModes;
extern CFRunLoopRef CFRunLoopGetMain(void);
extern CFRunLoopSourceRef CFMachPortCreateRunLoopSource(CFAllocatorRef, CFMachPortRef, long);
extern void CFRunLoopAddSource(CFRunLoopRef, CFRunLoopSourceRef, CFRunLoopMode);
extern void CFRunLoopRemoveSource(CFRunLoopRef, CFRunLoopSourceRef, CFRunLoopMode);
extern void CFMachPortInvalidate(CFMachPortRef);
extern void CFRelease(const void *);
extern CFMachPortRef CGEventTapCreate(unsigned int, unsigned int, unsigned int, CGEventMask,
                                    CGEventTapCallBack, void *);
extern void CGEventTapEnable(CFMachPortRef, _Bool);
extern _Bool CGPreflightListenEventAccess(void);
extern _Bool CGRequestListenEventAccess(void);
#endif

static CFMachPortRef inputTap;
static CFRunLoopSourceRef inputSource;
static void (*keyPressed)(int right);
static void (*mouseUsed)(void);
static int rightHand;

static CGEventRef HandleInput(CGEventTapProxy proxy, CGEventType type, CGEventRef event,
                              void *context)
{
    (void)proxy;
    (void)context;

    switch (type) {
    case kCGEventKeyDown:
        // Alternate the pose without consulting the key code or typed text.
        rightHand = !rightHand;
        keyPressed(rightHand);
        break;
    case kCGEventLeftMouseDown:
    case kCGEventRightMouseDown:
    case kCGEventOtherMouseDown:
    case kCGEventScrollWheel:
        mouseUsed();
        break;
    case kCGEventTapDisabledByTimeout:
        CGEventTapEnable(inputTap, 1);
        break;
    }
    return event;
}

int PetInputStart(void (*onKey)(int right), void (*onMouse)(void))
{
    if (inputTap) {
        return 1;
    }
    if (!onKey || !onMouse || !CGPreflightListenEventAccess()) {
        return 0;
    }

    CGEventMask mask = CGEventMaskBit(kCGEventKeyDown)
                     | CGEventMaskBit(kCGEventLeftMouseDown)
                     | CGEventMaskBit(kCGEventRightMouseDown)
                     | CGEventMaskBit(kCGEventOtherMouseDown)
                     | CGEventMaskBit(kCGEventScrollWheel);
    inputTap = CGEventTapCreate(kCGSessionEventTap, kCGHeadInsertEventTap,
                                kCGEventTapOptionListenOnly, mask, HandleInput, 0);
    if (!inputTap) {
        return 0;
    }
    inputSource = CFMachPortCreateRunLoopSource(0, inputTap, 0);
    if (!inputSource) {
        CFMachPortInvalidate(inputTap);
        CFRelease(inputTap);
        inputTap = 0;
        return 0;
    }

    keyPressed = onKey;
    mouseUsed = onMouse;
    rightHand = 0;
    CFRunLoopAddSource(CFRunLoopGetMain(), inputSource, kCFRunLoopCommonModes);
    return 1;
}

void PetInputPrompt(void)
{
    if (!CGPreflightListenEventAccess()) {
        (void)CGRequestListenEventAccess();
    }
}

void PetInputStop(void)
{
    if (!inputTap) {
        return;
    }

    CFRunLoopRemoveSource(CFRunLoopGetMain(), inputSource, kCFRunLoopCommonModes);
    CFMachPortInvalidate(inputTap);
    CFRelease(inputSource);
    CFRelease(inputTap);
    inputSource = 0;
    inputTap = 0;
    keyPressed = 0;
    mouseUsed = 0;
}
