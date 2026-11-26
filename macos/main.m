#import <AppKit/AppKit.h>
#import <CoreGraphics/CoreGraphics.h>
#include <math.h>
#include <stdlib.h>
#include "Pose.h"

extern int PetInputStart(void (*onKey)(int), void (*onMouse)(void));
extern void PetInputPrompt(void);
extern void PetInputStop(void);

enum { ViewWidth = 160, ViewHeight = 120, FrameCount = 61, AtlasColumns = 8 };

@interface PetView : NSView {
    NSPoint dragOffset;
    enum PetMood lastDrawnMood;
    BOOL lastDrewEffects;
}
- (void)tick:(NSTimer *)timer;
- (void)refreshInput:(NSTimer *)timer;
- (void)authorizeInput:(id)sender;
- (void)dock:(id)sender;
- (void)quit:(id)sender;
@end

typedef struct {
    double startedAt;
    CGFloat x;
    CGFloat velocity;
} Keycap;

static PetPose pose = { .lastKeyAt = -10, .mouseAt = -10 };
static Keycap keycaps[14];
static unsigned nextKeycap;
static PetView *pet;
static NSMenu *menu;
static NSMenuItem *permissionItem;
static NSStatusItem *statusItem;
static NSImage *idle, *fast, *desk, *deskClicked, *frames[FrameCount];

static double Now(void)
{
    return [[NSProcessInfo processInfo] systemUptime];
}

static NSImage *LoadImage(NSString *name)
{
    NSString *path = [[NSBundle mainBundle] pathForResource:name ofType:@"png"];
    return path ? [[NSImage alloc] initWithContentsOfFile:path] : nil;
}

static BOOL LoadArt(void)
{
    idle = LoadImage(@"Idle");
    fast = LoadImage(@"Fast");
    desk = LoadImage(@"Desk");
    deskClicked = LoadImage(@"DeskClicked");
    __attribute__((objc_precise_lifetime)) NSImage *sheet = LoadImage(@"Typing");
    CGImageRef atlas = [sheet CGImageForProposedRect:NULL context:nil hints:nil];
    if (!idle || !fast || !desk || !deskClicked || !atlas)
        return NO;
    size_t width = CGImageGetWidth(atlas);
    size_t height = CGImageGetHeight(atlas);
    if (width == 0 || height != width || width % AtlasColumns)
        return NO;
    size_t side = width / AtlasColumns;
    for (int index = 0; index < FrameCount; ++index) {
        CGRect cell = CGRectMake(index % AtlasColumns * side, index / AtlasColumns * side, side, side);
        CGImageRef image = CGImageCreateWithImageInRect(atlas, cell);
        if (!image)
            return NO;
        frames[index] = [[NSImage alloc] initWithCGImage:image size:NSMakeSize(side, side)];
        CGImageRelease(image);
    }
    return YES;
}

static void Draw(NSImage *image, CGFloat x, CGFloat y, CGFloat width, CGFloat height)
{
    [image drawInRect:NSMakeRect(x / 2, y / 2, width / 2, height / 2)
             fromRect:NSZeroRect operation:NSCompositingOperationSourceOver fraction:1
       respectFlipped:YES hints:nil];
}

static void OnKey(int right)
{
    double now = Now();
    PetKeyDown(&pose, now, (int)arc4random_uniform(3) * 10 +
              (right ? 5 : 0) + (int)arc4random_uniform(5));
    keycaps[nextKeycap] = (Keycap){ now, right ? 205 : 137, (int)arc4random_uniform(69) - 34 };
    nextKeycap = (nextKeycap + 1) % 14;
    [pet setNeedsDisplay:YES];
}

static void OnClick(void)
{
    pose.mouseAt = Now();
    [pet setNeedsDisplay:YES];
}

static NSScreen *ScreenAt(NSPoint point)
{
    for (NSScreen *screen in [NSScreen screens])
        if (NSPointInRect(point, [screen frame]))
            return screen;
    return [NSScreen mainScreen];
}

@implementation PetView

- (BOOL)isFlipped { return YES; }
- (BOOL)acceptsFirstMouse:(NSEvent *)event { return YES; }

- (void)drawRect:(NSRect)dirty
{
    [[NSColor clearColor] setFill];
    NSRectFillUsingOperation(dirty, NSCompositingOperationCopy);
    double now = Now();
    double elapsed = now - pose.startedAt;
    enum PetMood mood = PetMoodAt(&pose, now);
    if (mood == PetIdle)
        Draw(idle, 80, 11, 192, 181);
    else if (mood == PetTyping)
        Draw(frames[(size_t)fmod(elapsed * 50, FrameCount)], 76, 7, 190, 190);
    else
        Draw(fast, 85 + 2.5 * sin(elapsed * 39), 20 + 1.8 * cos(elapsed * 31), 172, 178);

    Draw(now - pose.mouseAt < 0.18 ? deskClicked : desk, 0, 0, 320, 240);
    if (now - pose.lastKeyAt < 0.16) {
        int row = pose.litKey / 10;
        int column = pose.litKey % 10;
        CGFloat x = 112 - row * 4 + column * (15.5 + row * 0.8);
        [[NSColor colorWithSRGBRed:1 green:0.78 blue:0.25 alpha:0.82] setFill];
        [[NSBezierPath bezierPathWithRoundedRect:NSMakeRect(x / 2, (175 + row * 10) / 2.0,
          (12 + row * 0.8) / 2, 3.1) xRadius:1 yRadius:1] fill];
    }

    for (int i = 0; i < 14; ++i) {
        Keycap cap = keycaps[i];
        double age = now - cap.startedAt;
        if (cap.startedAt == 0 || age >= 0.58)
            continue;
        CGFloat x = (cap.x + cap.velocity * age) / 2;
        CGFloat y = (177 - 125 * age + 105 * age * age) / 2;
        CGFloat alpha = 1 - age / 0.58;
        [[NSColor colorWithSRGBRed:0.96 green:0.9 blue:0.79 alpha:alpha] setFill];
        [[NSBezierPath bezierPathWithRoundedRect:NSMakeRect(x - 3, y - 3, 6, 5.5)
                                       xRadius:1.2 yRadius:1.2] fill];
        [[NSColor colorWithSRGBRed:0.26 green:0.25 blue:0.25 alpha:alpha] setFill];
        NSRectFill(NSMakeRect(x - 1.1, y - 0.5, 2.2, 0.6));
    }
    lastDrawnMood = mood;
    lastDrewEffects = now - pose.mouseAt < 0.18 || now - pose.lastKeyAt < 0.6;
}

- (void)tick:(NSTimer *)timer
{
    double now = Now();
    enum PetMood mood = PetMoodAt(&pose, now);
    if (mood != PetIdle || mood != lastDrawnMood || lastDrewEffects)
        [self setNeedsDisplay:YES];
}

- (void)refreshInput:(NSTimer *)timer
{
    [permissionItem setHidden:PetInputStart(OnKey, OnClick) != 0];
}

- (void)authorizeInput:(id)sender
{
    PetInputPrompt();
    [self refreshInput:nil];
}

- (void)dock:(id)sender
{
    NSRect visible = [ScreenAt([NSEvent mouseLocation]) visibleFrame];
    [[self window] setFrameOrigin:NSMakePoint(NSMaxX(visible) - ViewWidth - 12, NSMinY(visible) + 8)];
}

- (void)mouseDown:(NSEvent *)event
{
    NSPoint pointer = [NSEvent mouseLocation];
    NSPoint origin = [[self window] frame].origin;
    dragOffset = NSMakePoint(pointer.x - origin.x, pointer.y - origin.y);
    OnClick();
}

- (void)mouseDragged:(NSEvent *)event
{
    NSPoint pointer = [NSEvent mouseLocation];
    NSRect visible = [ScreenAt(pointer) visibleFrame];
    CGFloat x = fmax(NSMinX(visible), fmin(NSMaxX(visible) - ViewWidth, pointer.x - dragOffset.x));
    CGFloat y = fmax(NSMinY(visible), fmin(NSMaxY(visible) - ViewHeight, pointer.y - dragOffset.y));
    [[self window] setFrameOrigin:NSMakePoint(x, y)];
}

- (void)rightMouseDown:(NSEvent *)event
{
    [NSMenu popUpContextMenu:menu withEvent:event forView:self];
}

- (void)quit:(id)sender
{
    PetInputStop();
    [NSApp terminate:nil];
}

@end

static NSMenuItem *AddMenuItem(NSString *title, SEL action)
{
    NSMenuItem *item = [menu addItemWithTitle:title action:action keyEquivalent:@""];
    [item setTarget:pet];
    return item;
}

int main(void)
{
    @autoreleasepool {
        [NSApplication sharedApplication];
        [NSApp setActivationPolicy:NSApplicationActivationPolicyAccessory];
        if (!LoadArt()) {
            NSAlert *alert = [[NSAlert alloc] init];
            [alert setMessageText:@"奶龙桌宠无法读取素材"];
            [alert setInformativeText:@"请重新解压压缩包，再打开奶龙桌宠。"];
            [alert runModal];
            return 1;
        }

        NSRect bounds = NSMakeRect(0, 0, ViewWidth, ViewHeight);
        __attribute__((objc_precise_lifetime)) NSPanel *panel = [[NSPanel alloc] initWithContentRect:bounds
                           styleMask:NSWindowStyleMaskBorderless | NSWindowStyleMaskNonactivatingPanel
                           backing:NSBackingStoreBuffered defer:NO];
        [panel setTitle:@"奶龙桌宠"];
        [panel setOpaque:NO];
        [panel setBackgroundColor:[NSColor clearColor]];
        [panel setHasShadow:NO];
        [panel setHidesOnDeactivate:NO];
        [panel setLevel:NSFloatingWindowLevel];
        [panel setCollectionBehavior:NSWindowCollectionBehaviorCanJoinAllSpaces |
                                      NSWindowCollectionBehaviorFullScreenAuxiliary];
        pet = [[PetView alloc] initWithFrame:bounds];
        [panel setContentView:pet];

        menu = [[NSMenu alloc] initWithTitle:@"奶龙桌宠"];
        permissionItem = AddMenuItem(@"启用跨应用按键", @selector(authorizeInput:));
        AddMenuItem(@"回到右下角", @selector(dock:));
        AddMenuItem(@"退出桌宠", @selector(quit:));
        statusItem = [[NSStatusBar systemStatusBar] statusItemWithLength:NSVariableStatusItemLength];
        [[statusItem button] setTitle:@"奶龙"];
        [statusItem setMenu:menu];

        [pet dock:nil];
        [panel orderFrontRegardless];
        [pet refreshInput:nil];
        NSRunLoop *loop = [NSRunLoop mainRunLoop];
        [loop addTimer:[NSTimer timerWithTimeInterval:1.0 / 60 target:pet
                       selector:@selector(tick:) userInfo:nil repeats:YES] forMode:NSRunLoopCommonModes];
        [loop addTimer:[NSTimer timerWithTimeInterval:2 target:pet
                       selector:@selector(refreshInput:) userInfo:nil repeats:YES] forMode:NSRunLoopCommonModes];
        [NSApp run];
        PetInputStop();
    }
    return 0;
}
