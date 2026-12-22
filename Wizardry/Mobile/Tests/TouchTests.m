// Standalone iOS Simulator check. Include the real overlay and intercept only
// outgoing SDL events, so the test never needs a game install or a save.
#import "../Controls.m"
#import "../GameSurface.m"
#include <assert.h>

// Inject only the division that UIKit would report. Use the real controller
// for sizing, cancellation and transitions between inner and outer displays.
@interface TestSurface : GameSurface
@property(nonatomic) CGRect gap;
@end
@implementation TestSurface
- (CGRect)laptopDivision { return self.gap; }
@end

// No UIApplicationMain in the test executable. Exercise the same attachment
// path with a window stand-in and a real Metal-backed UIView.
@interface TestWindow : NSObject
@property(nonatomic,strong) UIViewController *rootViewController;
@end
@implementation TestWindow
- (void)makeKeyAndVisible {}
- (void)layoutIfNeeded {}
@end
@interface TestRenderer : UIViewController
@property(nonatomic) int keyboardEvents;
@end
@implementation TestRenderer
- (void)keyboardChanged:(NSNotification *)note { self.keyboardEvents++; }
@end
@interface TestMetalView : UIView
@end
@implementation TestMetalView
+ (Class)layerClass { return CAMetalLayer.class; }
@end

static int lastKey, lastButton;
static BOOL leftHeld, rightHeld, upHeld;
SDL_Scancode SDL_GetScancodeFromKey(SDL_Keycode code, SDL_Keymod *modstate) { return SDL_SCANCODE_UNKNOWN; }
bool SDL_PushEvent(SDL_Event *event) {
    if (event->type == SDL_EVENT_KEY_DOWN || event->type == SDL_EVENT_KEY_UP) {
        assert(event->key.key != SDLK_LEFT && event->key.key != SDLK_RIGHT);
        if (event->key.key == SDLK_F13) leftHeld = event->key.down;
        if (event->key.key == SDLK_F14) rightHeld = event->key.down;
        if (event->key.key == SDLK_UP) upHeld = event->key.down;
    }
    switch (event->type) {
        case SDL_EVENT_KEY_DOWN: lastKey = event->key.key; break;
        case SDL_EVENT_KEY_UP: lastKey = 0; break;
        case SDL_EVENT_MOUSE_BUTTON_DOWN: lastButton = event->button.button; break;
        case SDL_EVENT_MOUSE_BUTTON_UP: lastButton = 0; break;
    }
    return 1;
}
const char *SDL_GetError(void) { return "unexpected SDL error"; }

@interface Contact : NSObject
@property(nonatomic) CGPoint position;
@end
@implementation Contact
- (CGPoint)locationInView:(UIView *)view { return self.position; }
@end
static NSSet *contact(Contact *touch) { return [NSSet setWithObject:touch]; }
static void move(Contact *touch, CGFloat x, CGFloat y) {
    touch.position = CGPointMake(x, y);
    [pad touchesMoved:contact(touch) withEvent:nil];
}
static void stationary(void) {
    int dx = -90, dy = 30; // A late, synthetic SDL mouse event.
    collection_take_look(&dx, &dy);
    assert(!dx && !dy);
}

// Send the same drag over 200 ms, independent of simulator scheduling.
static int swipe(int hz, CGFloat speed, CGFloat travel, BOOL vertical, BOOL casting) {
    Contact *finger = [Contact new];
    pad.lookScale = speed;
    CGPoint start = casting ? pad.buttons[5].center : CGPointMake(400, 140);
    finger.position = start;
    [pad touchesBegan:contact(finger) withEvent:nil];
    assert((casting ? pad.held[@5] : pad.look) == (UITouch *)finger);
    pad.sampledAt = 1;
    int total = 0, frames = hz / 5;
    for (int frame = 1; frame <= frames; ++frame) {
        CGFloat offset = travel * frame / frames;
        move(finger, start.x + (vertical ? 0 : offset), start.y + (vertical ? offset : 0));
        int x, y;
        takeLookAt(1 + (double)frame / hz, &x, &y);
        assert(vertical ? x == 0 : y == 0);
        total += vertical ? y : x;
    }
    [pad touchesEnded:contact(finger) withEvent:nil];
    stationary();
    return total;
}

static void testTurnSpeed(void) {
    CGFloat previous = pad.lookScale;
    for (int hz = 30; hz <= 120; hz *= 2) {
        int low = swipe(hz, 0.5, 200, NO, NO);
        int normal = swipe(hz, 2, 200, NO, NO);
        int high = swipe(hz, 4, 200, NO, NO);
        int pitch = swipe(hz, 4, 200, YES, NO);
        int aim = swipe(hz, 4, -200, NO, YES);
        printf("%d Hz: low %d, default %d, max %d, pitch %d, cast %d\n",
               hz, low, normal, high, pitch, aim);
        assert(abs(low - 99) <= hz / 10);
        // Integrated speed caps, allowing half a unit of rounding per
        // frame and the initial three points of touch slop.
        assert(abs(normal - 595) <= hz / 10 + 12);
        assert(abs(high - 1020) <= hz / 10);
        assert(swipe(hz, 4, -200, NO, NO) == -high);
        assert(abs(pitch - 170) <= hz / 10 && aim == -pitch);
    }
    // A slow correction stays one-to-one with the selected multiplier.
    assert(swipe(60, 2, 24, NO, NO) == 42);
    assert(swipe(60, 4, 24, NO, NO) == 84);
    Contact *cast = [Contact new];
    cast.position = pad.buttons[5].center;
    [pad touchesBegan:contact(cast) withEvent:nil];
    assert(swipe(60, 4, 200, NO, NO) == 168);
    [pad touchesEnded:contact(cast) withEvent:nil];
    assert(!lastButton);
    pad.pitchSign = -1;
    assert(swipe(60, 4, 200, YES, NO) == -168);
    pad.pitchSign = 1;
    pad.lookScale = previous;
}

int main(void) {
    @autoreleasepool {
        UIView *root = [[UIView alloc] initWithFrame:CGRectMake(0,0,874,402)];
        InstallControls(root);
        LayoutControls(root.bounds, root.bounds, NO);
        [root layoutIfNeeded];
        [pad layoutIfNeeded];
        assert(pad && pad.ring.bounds.size.width > 0);
        testTurnSpeed();
        Contact *stick = [Contact new], *look = [Contact new], *cast = [Contact new];
        stick.position = pad.ring.center;
        [pad touchesBegan:contact(stick) withEvent:nil];
        move(stick, stick.position.x + 80, stick.position.y);
        assert(lastKey == SDLK_F14 && rightHeld && !leftHeld);
        stationary();
        look.position = CGPointMake(350,150);
        [pad touchesBegan:contact(look) withEvent:nil];
        move(look,351,151);
        stationary();
        move(look,800,300);
        int x = 0, y = 0;
        takeLookAt(pad.sampledAt + 1./120., &x,&y);
        assert(x > 0 && y > 0 && hypot(x,y) < 30);
        stationary();
        move(look,410,151);
        [pad touchesCancelled:contact(look) withEvent:nil];
        stationary();
        assert(lastKey == SDLK_F14);
        cast.position = pad.buttons[5].center;
        [pad touchesBegan:contact(cast) withEvent:nil];
        assert(lastButton == SDL_BUTTON_LEFT);
        move(cast,cast.position.x-12,cast.position.y);
        collection_take_look(&x,&y);
        assert(x < 0 && !y);
        move(cast,320,160);
        [pad touchesEnded:contact(cast) withEvent:nil];
        stationary();
        assert(!lastButton);
        ReleaseControls();
        assert(!lastKey && !pad.stick && !pad.look);
        for (NSValue *point in @[[NSValue valueWithCGPoint:CGPointMake(427,401)],
                                 [NSValue valueWithCGPoint:CGPointMake(861,4)]]) {
            look.position = point.CGPointValue;
            [pad touchesBegan:contact(look) withEvent:nil];
            move(look,420,190);
            stationary();
            [pad touchesEnded:contact(look) withEvent:nil];
        }
        root.frame = CGRectMake(0,0,669,951);
        LayoutControls(CGRectMake(0,0,669,455),CGRectMake(0,496,669,455),YES);
        [root layoutIfNeeded];
        [pad layoutIfNeeded];
        assert(pad.laptop && !pad.deck.hidden && CGRectContainsRect(pad.controller,pad.ring.frame));
        float left, top;
        collection_health_origin(&left, &top);
        assert(left * 669 >= 20 && top * 455 >= 20);
        for (UIButton *label in pad.buttons) assert(CGRectContainsRect(pad.controller,label.frame));
        assert(![pad pointInside:CGPointMake(301,479) withEvent:nil]);
        stick.position = pad.ring.center;
        [pad touchesBegan:contact(stick) withEvent:nil];
        move(stick, pad.ring.center.x-65,pad.ring.center.y-65);
        assert(leftHeld && upHeld && !rightHeld);
        stationary();
        move(stick, pad.ring.center.x+65,pad.ring.center.y);
        assert(!leftHeld && !upHeld && rightHeld);
        stationary();
        [pad touchesCancelled:contact(stick) withEvent:nil];
        assert(!rightHeld);
        for (int panel = 0; panel < 2; ++panel) {
            look.position = CGPointMake(330,210 + panel*496);
            [pad touchesBegan:contact(look) withEvent:nil];
            move(look,344,look.position.y);
            collection_take_look(&x,&y);
            assert(x > 0 && !y);
            collection_update_controls(0, 0);
            assert(!pad.playing && !pad.look && ![pad pointInside:CGPointMake(330,210) withEvent:nil]);
            stationary();
            collection_update_controls(1, 0);
        }
        TestSurface *host = [TestSurface new];
        host.gap = CGRectNull;
        host.view.frame = CGRectMake(0,0,669,951);
        host.renderer = [UIViewController new];
        [host.view addSubview:host.renderer.view];
        InstallControls(host.view);
        [host viewDidLayoutSubviews];
        assert(!pad.laptop && host.renderer.view.frame.size.height == 501);
        host.gap = CGRectMake(0,455.5,669,40);
        [host viewDidLayoutSubviews];
        [host.view layoutIfNeeded];
        assert(CGRectEqualToRect(host.renderer.view.frame, CGRectMake(0,0,669,455)));
        assert(CGRectEqualToRect(pad.controller, CGRectMake(0,496,669,455)));
        [pad layoutIfNeeded];
        stick.position = pad.ring.center;
        [pad touchesBegan:contact(stick) withEvent:nil];
        move(stick, pad.ring.center.x-65,pad.ring.center.y-65);
        assert(leftHeld && upHeld);
        cast.position = pad.buttons[5].center;
        [pad touchesBegan:contact(cast) withEvent:nil];
        assert(lastButton == SDL_BUTTON_LEFT);
        host.gap = CGRectNull;
        host.view.frame = CGRectMake(0,0,874,402);
        [host viewDidLayoutSubviews];
        assert(!lastButton && !pad.laptop && pad.deck.hidden);
        assert(!leftHeld && !upHeld && !rightHeld);
        assert(CGRectEqualToRect(host.renderer.view.frame, host.view.bounds));
        collection_update_controls(0, 1);
        assert(![pad pointInside:CGPointMake(400,200) withEvent:nil]);
        assert(pad.buttons[2].hidden && !pad.buttons[0].hidden);
        TestWindow *window = [TestWindow new];
        TestRenderer *renderer = [TestRenderer new];
        window.rootViewController = renderer;
        assert(!collection_attach((__bridge void *)window));
        renderer.view = [TestMetalView new];
        assert(collection_attach((__bridge void *)window));
        assert(renderer.parentViewController == window.rootViewController);
        assert(pad.superview == renderer.view.superview);
        UITapGestureRecognizer *tap = (id)activeSurface.view.gestureRecognizers.lastObject;
        assert(tap.numberOfTouchesRequired == 3);
        collection_refresh(1, 1);
        assert(pad.hidden && tap.enabled && !tap.view.hidden);
        [activeSurface requestSettings:tap];
        assert(collection_requested() == 1 && !collection_requested());
        collection_refresh(128, 1);
        assert(!pad.hidden && activeSurface.shortcuts.hidden);
        collection_refresh(128 | 2048, 1);
        assert(!activeSurface.shortcuts.hidden);
        for (UIButton *button in activeSurface.shortcuts.arrangedSubviews) {
            assert([[button actionsForTarget:activeSurface forControlEvent:UIControlEventTouchUpInside] containsObject:@"toggleShortcut:"]);
            [activeSurface toggleShortcut:button];
            assert(collection_requested() == button.tag);
        }
        collection_prepare(1);
        assert(!hp2 && !hp3);
        puts("PASS three finger settings, hide and restore, independent movement shortcuts");
        NSNotificationCenter *center = NSNotificationCenter.defaultCenter;
        [center addObserver:renderer selector:@selector(keyboardChanged:) name:UIKeyboardWillHideNotification object:nil];
        [center postNotificationName:UIKeyboardWillHideNotification object:nil];
        assert(renderer.keyboardEvents == 1);
        collection_detach((__bridge void *)window);
        assert(window.rootViewController == renderer && !renderer.parentViewController);
        [center postNotificationName:UIKeyboardWillHideNotification object:nil];
        assert(renderer.keyboardEvents == 1);
        puts("PASS deactivation keyboard notification skips retired SDL controller");
        collection_detach((__bridge void *)window);
        assert(window.rootViewController == renderer);
        puts("PASS clean Metal controller detachment");
        collection_prepare(2);
        UIView *chamber = [[UIView alloc] initWithFrame:CGRectMake(0,0,669,951)];
        InstallControls(chamber);
        LayoutControls(CGRectMake(0,0,669,465), CGRectMake(0,486,669,465), YES);
        [chamber layoutIfNeeded];
        [pad layoutIfNeeded];
        assert(pad.laptop && [pad.buttons[3].accessibilityLabel isEqual:@"Potion"]);
        assert(pad.actionPadding == 0);
        int actions[] = {SDLK_ESCAPE, SDLK_TAB, SDLK_RETURN, SDLK_SPACE, -SDL_BUTTON_RIGHT, -SDL_BUTTON_LEFT};
        for (int i = 0; i < 6; ++i) {
            assert(CGRectContainsRect(pad.controller, pad.buttons[i].frame));
            cast.position = pad.buttons[i].center;
            [pad touchesBegan:contact(cast) withEvent:nil];
            assert(actions[i] == (lastKey ? lastKey : -lastButton));
            [pad touchesEnded:contact(cast) withEvent:nil];
            assert(!lastKey && !lastButton);
        }
        stick.position = pad.ring.center;
        [pad touchesBegan:contact(stick) withEvent:nil];
        move(stick,pad.ring.center.x+60,pad.ring.center.y-60);
        assert(rightHeld && upHeld);
        collection_update_controls(0,0);
        assert(!rightHeld && !upHeld && pad.ring.hidden && !pad.buttons[2].hidden);
        assert(![pad pointInside:CGPointMake(301,200) withEvent:nil]);
        puts("PASS HP2 laptop controls, Map, Skip, Potion, Jump, Cast and menu handoff");
        collection_prepare(3);
        GameSurface *duo = [GameSurface new];
        duo.view.frame = CGRectMake(0,0,678,466);
        duo.forceLaptop = NO;
        assert(CGRectIsNull(duo.laptopDivision));
        duo.partiallyOpen = YES;
        assert(CGRectGetMidY(duo.laptopDivision) == 233);
        assert(duo.supportedInterfaceOrientations & UIInterfaceOrientationMaskPortrait);
        duo.view.frame = CGRectMake(0,0,466,678);
        duo.renderer = [UIViewController new];
        [duo.view addSubview:duo.renderer.view];
        InstallControls(duo.view);
        duo.partiallyOpen = NO;
        [duo viewDidLayoutSubviews];
        assert(!pad.laptop && duo.renderer.view.frame.size.height == 349);
        duo.partiallyOpen = YES;
        [duo viewDidLayoutSubviews];
        assert(pad.laptop && CGRectEqualToRect(duo.renderer.view.frame,CGRectMake(0,0,466,329)));
        assert(CGRectEqualToRect(pad.controller,CGRectMake(0,349,466,329)));
        duo.view.frame = CGRectMake(0,0,678,466);
        duo.partiallyOpen = NO;
        duo.forceLaptop = YES;
        assert(CGRectGetMidY(duo.laptopDivision) == 233);
        duo.view.frame = CGRectMake(0,0,874,402);
        assert(CGRectIsNull(duo.laptopDivision));
        puts("PASS Duo hinge fallback, forced split and cover screen");
        duo.forceLaptop = NO;
        for (int year = 1; year <= 3; ++year) {
            collection_prepare(year);
            [pad removeFromSuperview];
            InstallControls(duo.view);
            for (NSValue *size in @[[NSValue valueWithCGSize:CGSizeMake(375,667)],
                                    [NSValue valueWithCGSize:CGSizeMake(382,678)],
                                    [NSValue valueWithCGSize:CGSizeMake(402,874)],
                                    [NSValue valueWithCGSize:CGSizeMake(440,956)]]) {
                CGSize screen = size.CGSizeValue;
                duo.view.frame = (CGRect){CGPointZero, screen};
                [duo viewDidLayoutSubviews];
                [duo.view layoutIfNeeded];
                [pad layoutIfNeeded];
                assert(pad.laptop && CGRectGetMaxY(pad.field) == floor(screen.height / 2));
                assert(CGRectGetMinY(pad.controller) == CGRectGetMaxY(pad.field));
                assert(CGRectContainsRect(pad.controller, pad.ring.frame));
                if (year == 1 || year == 2) {
                    UIButton *action = pad.buttons[3];
                    assert([action.accessibilityLabel isEqual:(year == 1 ? @"Broom boost" : @"Potion")]);
                    NSString *icon = year == 1 ? @"wind" : ([UIImage systemImageNamed:@"flask.fill"] ? @"flask.fill" : @"cross.fill");
                    UIImage *expected = [UIImage systemImageNamed:icon withConfiguration:action.configuration.image.configuration];
                    assert([action.configuration.image isEqual:expected]);
                    cast.position = action.center;
                    [pad touchesBegan:contact(cast) withEvent:nil];
                    assert(lastKey == (year == 1 ? SDLK_A : SDLK_SPACE));
                    [pad touchesEnded:contact(cast) withEvent:nil];
                    assert(!lastKey);
                }
                for (UIButton *button in pad.buttons) {
                    assert(CGRectContainsRect(pad.controller, button.frame));
                    assert(button.configuration.image && button.accessibilityLabel.length > 0);
                    assert(button.configuration.image.size.width <= button.bounds.size.width - 6);
                    assert(button.configuration.image.size.height <= button.bounds.size.height - 6);
                    assert([pad hitTest:button.center withEvent:nil] == pad);
                    if (button.tag < 3) continue;
                    CGRect target = [pad targetForButton:button];
                    assert(target.size.width >= 65 && CGRectContainsRect(pad.controller, target));
                    assert(!CGRectIntersectsRect(target, CGRectInset(pad.ring.frame,-18,-18)));
                    for (UIButton *other in pad.buttons)
                        if (button != other) assert(!CGRectIntersectsRect(target, [pad targetForButton:other]));
                    // Just outside the visible circle should still press the right action.
                    cast.position = CGPointMake(CGRectGetMinX(button.frame) - 1, button.center.y);
                    [pad touchesBegan:contact(cast) withEvent:nil];
                    assert(pad.held[@(button.tag)] == (UITouch *)cast && !pad.look && !pad.stick);
                    [pad touchesEnded:contact(cast) withEvent:nil];
                    assert(pad.held.count == 0);
                }
                duo.view.frame = CGRectMake(0,0,screen.height,screen.width);
                [duo viewDidLayoutSubviews];
                assert(!pad.laptop && CGRectEqualToRect(pad.field,duo.view.bounds));
                [pad layoutIfNeeded];
                assert(pad.actionPadding == 0);
            }
        }
        puts("PASS portrait upper game, lower touch controls and landscape return for all games");
        UIView *azkaban = [[UIView alloc] initWithFrame:CGRectMake(0,0,950,670)];
        InstallControls(azkaban);
        LayoutControls(CGRectMake(0,0,950,325), CGRectMake(0,345,950,325), YES);
        [azkaban layoutIfNeeded];
        [pad layoutIfNeeded];
        assert(pad.laptop && CGRectGetMinY(pad.ring.frame) >= 345);
        int pw, ph;
        assert(!collection_read_hp3(&pw,&ph,&x,&y) && pw*325 == ph*950);
        stick.position = pad.ring.center;
        assert([azkaban hitTest:stick.position withEvent:nil] == pad);
        [pad touchesBegan:contact(stick) withEvent:nil];
        move(stick, pad.ring.center.x+65, pad.ring.center.y-65);
        assert(pad.horizontal == SDLK_D && pad.vertical == SDLK_W);
        assert(collection_read_hp3(&pw,&ph,&x,&y) == ((1u<<9)|(1u<<6)));
        stationary();
        move(stick, pad.ring.center.x-65, pad.ring.center.y+65);
        assert(pad.horizontal == SDLK_A && pad.vertical == SDLK_S);
        assert(collection_read_hp3(&pw,&ph,&x,&y) == ((1u<<7)|(1u<<8)));
        [pad touchesEnded:contact(stick) withEvent:nil];
        assert(!collection_read_hp3(&pw,&ph,&x,&y));
        assert(!pad.horizontal && !pad.vertical);
        for (int i = 0; i < 6; ++i) {
            cast.position = pad.buttons[i].center;
            assert([azkaban hitTest:cast.position withEvent:nil] == pad);
            [pad touchesBegan:contact(cast) withEvent:nil];
            [pad touchesEnded:contact(cast) withEvent:nil];
            assert(collection_read_hp3(&pw,&ph,&x,&y) == (1u<<i));
            assert(!collection_read_hp3(&pw,&ph,&x,&y));
            assert(!lastButton && !lastKey);
        }
        look.position = CGPointMake(480,130);
        assert([azkaban hitTest:look.position withEvent:nil] == pad);
        [pad touchesBegan:contact(look) withEvent:nil];
        move(look,510,130);
        [pad touchesEnded:contact(look) withEvent:nil];
        assert(!collection_read_hp3(&pw,&ph,&x,&y) && x > 0 && !y);
        stationary();
        collection_update_controls(0, 0);
        assert([pad.buttons[2].accessibilityLabel isEqual:@"Skip"] && ![pad pointInside:CGPointMake(480,130) withEvent:nil]);
        collection_update_controls(1, 0);
        assert([pad.buttons[2].accessibilityLabel isEqual:@"Use"] && [pad pointInside:CGPointMake(480,130) withEvent:nil]);
        puts("PASS HP3 laptop controls, WASD, actions, skip and menu taps");
        puts("PASS Metal controller attachment and fallback");
        puts("PASS stick strafe, diagonals, direction reversal and no camera input");
        puts("PASS fold, unfold, cover, held button reset and spell tracing");
        puts("PASS touch routing, cancellation, flick cap, cast, edges, laptop layout and menu reset");
    }
}
