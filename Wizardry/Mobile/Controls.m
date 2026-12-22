#import <UIKit/UIKit.h>
#import <SDL3/SDL.h>

// HP3 polls UIKit once per simulation step. Keep short presses for a full
// tick even when both ends of a tap arrive between two frames.
static BOOL hp2, hp3;
static const int hp3Keys[] = {SDLK_ESCAPE, SDLK_TAB, SDLK_RETURN, SDLK_LSHIFT,
    -SDL_BUTTON_RIGHT, -SDL_BUTTON_LEFT, SDLK_W, SDLK_A, SDLK_S, SDLK_D};
static unsigned heldKeys, pressedKeys;

// Negative keys stand for the two mouse buttons in the original bindings.
static void Send(int key, BOOL down) {
    if (hp3) {
        for (unsigned i = 0; i < sizeof hp3Keys / sizeof *hp3Keys; ++i) {
            if (hp3Keys[i] != key) continue;
            if (down) {
                heldKeys |= 1u << i;
                pressedKeys |= 1u << i;
            } else heldKeys &= ~(1u << i);
            return;
        }
        return;
    }
    SDL_Event e = {0};
    if (key < 0) {
        e.type = down ? SDL_EVENT_MOUSE_BUTTON_DOWN : SDL_EVENT_MOUSE_BUTTON_UP;
        e.button.button = -key;
        e.button.down = down;
        e.button.clicks = 1;
    } else {
        e.type = down ? SDL_EVENT_KEY_DOWN : SDL_EVENT_KEY_UP;
        e.key.key = key;
        e.key.raw = 1;
        e.key.scancode = SDL_GetScancodeFromKey(key, NULL);
        e.key.down = down;
    }
    if (!SDL_PushEvent(&e)) NSLog(@"Collection input error %s", SDL_GetError());
}

UIButtonConfiguration *ControlAppearance(BOOL primary) {
    UIColor *gold = [UIColor colorWithRed:1 green:0.83 blue:0.48 alpha:1];
    UIColor *ink = [UIColor colorWithRed:0.04 green:0.09 blue:0.14 alpha:1];
    UIButtonConfiguration *config;
    if (@available(iOS 26.0, *)) {
        config = primary ? UIButtonConfiguration.prominentGlassButtonConfiguration :
                           UIButtonConfiguration.glassButtonConfiguration;
    } else {
        config = UIButtonConfiguration.filledButtonConfiguration;
        config.baseBackgroundColor = [ink colorWithAlphaComponent:0.78];
        config.background.strokeColor = [UIColor colorWithWhite:1 alpha:0.48];
        config.background.strokeWidth = 1;
    }
    if (primary) config.baseBackgroundColor = gold;
    config.baseForegroundColor = primary ? ink : UIColor.whiteColor;
    config.cornerStyle = UIButtonConfigurationCornerStyleCapsule;
    config.contentInsets = NSDirectionalEdgeInsetsZero;
    return config;
}

@interface Pad : UIView
@property(nonatomic, strong) NSArray<UIButton *> *buttons;
@property(nonatomic, strong) UIView *ring, *knob;
@property(nonatomic, weak) UITouch *stick, *look;
@property(nonatomic, strong) NSMutableDictionary<NSNumber *, UITouch *> *held;
@property(nonatomic) CGPoint delta, lookAnchor, castAnchor;
@property(nonatomic) BOOL looking, aiming, laptop;
@property(nonatomic) CGRect field, controller;
@property(nonatomic) CGFloat actionPadding;
@property(nonatomic, strong) UIView *deck;
@property(nonatomic, strong) UILabel *hint;
@property(nonatomic) CFTimeInterval sampledAt;
@property(nonatomic) CGFloat lookScale, pitchSign;
@property(nonatomic) BOOL keepVisible, playing, tracing;
@property(nonatomic) int horizontal, vertical;
@end

static __weak Pad *pad;
void collection_prepare(int volume) {
    hp2 = volume == 2;
    hp3 = volume == 3;
    pressedKeys = heldKeys = 0;
}
static const int hp2Keys[] = {SDLK_ESCAPE, SDLK_TAB, SDLK_RETURN, SDLK_SPACE, -SDL_BUTTON_RIGHT, -SDL_BUTTON_LEFT};
static const int keys[] = {SDLK_ESCAPE, SDLK_RETURN, SDLK_SPACE, SDLK_A, -SDL_BUTTON_RIGHT, -SDL_BUTTON_LEFT};

@implementation Pad
- (instancetype)initWithFrame:(CGRect)frame {
    if ((self = [super initWithFrame:frame])) {
        self.multipleTouchEnabled = YES;
        NSUserDefaults *settings = NSUserDefaults.standardUserDefaults;
        self.lookScale = [settings objectForKey:@"LookSpeed"] ? [settings doubleForKey:@"LookSpeed"] : 2;
        self.pitchSign = [settings boolForKey:@"InvertLook"] ? -1 : 1;
        self.keepVisible = [settings boolForKey:@"KeepVisible"];
        self.autoresizingMask = UIViewAutoresizingFlexibleWidth | UIViewAutoresizingFlexibleHeight;
        _deck = [UIView new];
        _deck.backgroundColor = [UIColor colorWithRed:0.04 green:0.09 blue:0.14 alpha:1];
        _deck.userInteractionEnabled = NO;
        _deck.hidden = YES;
        [self addSubview:_deck];
        _hint = [UILabel new];
        _hint.text = @"Drag to look";
        _hint.font = [UIFont systemFontOfSize:15 weight:UIFontWeightMedium];
        _hint.textColor = [UIColor colorWithWhite:1 alpha:0.65];
        [_hint sizeToFit];
        [_deck addSubview:_hint];
        _held = [NSMutableDictionary dictionary];
        NSMutableArray *buttons = [NSMutableArray array];
        NSArray *titles = hp3 ? @[@"Menu",@"Map",@"Use",@"Walk",@"Jump",@"Cast"] :
                          hp2 ? @[@"Menu",@"Map",@"Skip",@"Potion",@"Jump",@"Cast"] :
                                @[@"Menu",@"Look",@"Skip",@"Broom boost",@"Jump",@"Cast"];
        for (NSString *title in titles) {
            UIButton *button = [UIButton buttonWithType:UIButtonTypeCustom];
            button.accessibilityLabel = title;
            button.overrideUserInterfaceStyle = UIUserInterfaceStyleDark;
            button.tag = buttons.count;
            [button addTarget:self action:@selector(activateButton:) forControlEvents:UIControlEventPrimaryActionTriggered];
            [buttons addObject:button];
            [self addSubview:button];
        }
        _buttons = buttons;
        for (NSUInteger i = 0; i < _buttons.count; ++i) [self styleButton:i];
        _ring = [UIView new];
        _ring.layer.borderWidth = 1;
        _ring.layer.borderColor = [UIColor colorWithWhite:1 alpha:0.44].CGColor;
        _ring.backgroundColor = [UIColor colorWithWhite:0 alpha:0.2];
        if (@available(iOS 26.0, *)) {
            UIGlassEffect *glass = [UIGlassEffect effectWithStyle:UIGlassEffectStyleRegular];
            glass.tintColor = [UIColor colorWithWhite:1 alpha:0.33];
            _knob = [[UIVisualEffectView alloc] initWithEffect:glass];
            _knob.clipsToBounds = YES;
        } else {
            _knob = [UIView new];
            _knob.backgroundColor = [UIColor colorWithWhite:1 alpha:0.65];
        }
        _ring.userInteractionEnabled = _knob.userInteractionEnabled = NO;
        [self addSubview:_ring];
        [self addSubview:_knob];
        [self scheduleDimming];
    }
    _playing = YES;
    return self;
}

// Leave the skip button visible during cinematics. Keep the full hit areas
// active, including on the first touch after the subtitle area has dimmed.
- (void)setLowerAlpha:(CGFloat)opacity {
    self.ring.alpha = self.knob.alpha = opacity;
    for (NSUInteger i = 3; i < self.buttons.count; ++i) self.buttons[i].alpha = opacity;
}
- (void)dim {
    if (!self.laptop && !self.stick && !self.look && self.held.count == 0) {
        [UIView animateWithDuration:0.32 delay:0
            options:UIViewAnimationOptionAllowUserInteraction | UIViewAnimationOptionBeginFromCurrentState
            animations:^{ [self setLowerAlpha:0.18]; } completion:nil];
    }
}
- (void)scheduleDimming {
    if (self.keepVisible || self.laptop) return;
    [NSObject cancelPreviousPerformRequestsWithTarget:self selector:@selector(dim) object:nil];
    [self performSelector:@selector(dim) withObject:nil afterDelay:3.5];
}

- (void)layoutSubviews {
    [super layoutSubviews];
    self.deck.frame = self.controller;
    CGRect safe = CGRectIntersection(self.controller, self.safeAreaLayoutGuide.layoutFrame);
    CGRect area = CGRectInset(safe, 10, 8);
    if (CGRectIsEmpty(area)) return;
    CGFloat x = CGRectGetMinX(area), y = CGRectGetMinY(area);
    CGFloat right = CGRectGetMaxX(area), bottom = CGRectGetMaxY(area);
    CGFloat d = MAX(44, MIN(74, MIN(area.size.width / 5.1, area.size.height / 4.4)));
    CGFloat r = d * 0.96;
    self.actionPadding = 0;
    if (self.laptop) {
        d = MAX(44, MIN(86, MIN(area.size.width / 7., area.size.height / 3.8)));
        r = d * 1.09;
        // On the cover and upright phones, grow only the three thumb actions.
        // Keep the stick's travel and the physical hinge layout unchanged.
        BOOL portrait = CGRectGetMinY(self.controller) == CGRectGetMaxY(self.field)
            && self.bounds.size.height >= self.bounds.size.width * 1.6;
        if (portrait) {
            d = MAX(d, MIN(76, MIN(area.size.width / 5.8, area.size.height / 3.6)));
            // The two closest button frames are 0.08 diameters apart vertically.
            self.actionPadding = d * 0.035;
        }
        x += area.size.width * 0.046;
        right -= area.size.width * 0.046;
        y += area.size.height * 0.07;
        bottom -= area.size.height * 0.13;
        CGFloat gapStart = x + 2*r, gapEnd = right - 2.15*d - self.actionPadding;
        self.hint.center = CGPointMake((portrait ? (gapStart + gapEnd)/2 : CGRectGetMidX(area)) - self.controller.origin.x,
                                      bottom - r - self.controller.origin.y);
        self.hint.hidden = (portrait ? gapEnd - gapStart : right - x - 4.4*d) < self.hint.bounds.size.width + 16;
    }
    self.ring.frame = CGRectMake(x, bottom - 2*r, 2*r, 2*r);
    self.ring.layer.cornerRadius = r;
    self.knob.bounds = CGRectMake(0, 0, r * 0.8, r * 0.8);
    self.knob.layer.cornerRadius = r * 0.4;
    if (!self.stick) self.knob.center = self.ring.center;
    for (int i = 0; i < 6; i++) {
        self.buttons[i].bounds = i < 3 ? CGRectMake(0,0,56,44) : CGRectMake(0,0,d,d);
    }
    CGFloat start = self.laptop ? x : MIN(right-198, x + MIN(174, area.size.width * 0.26));
    self.buttons[0].center = CGPointMake(start+30,y+22);
    self.buttons[1].center = CGPointMake(start+96,y+22);
    self.buttons[2].center = CGPointMake(right-30,y+22);
    self.buttons[3].center = CGPointMake(right-d*1.65,bottom-d*0.56);
    self.buttons[4].center = CGPointMake(right-d*0.51,bottom-d*0.51);
    self.buttons[5].center = CGPointMake(right-d*0.66,bottom-d*1.64);
}

- (BOOL)pointInside:(CGPoint)p withEvent:(UIEvent *)event {
    if (!self.playing) {
        // Let SDL handle menu taps and spell tracing on the actual Metal view.
        for (UIButton *button in self.buttons)
            if (!button.hidden && CGRectContainsPoint(button.frame, p)) return YES;
        return NO;
    }
    return CGRectContainsPoint(self.field, p) || CGRectContainsPoint(self.controller, p);
}

// Keep every finger on Pad. UIKit buttons provide visuals and accessibility,
// while Pad handles simultaneous holds, drag-to-aim and key releases.
- (UIView *)hitTest:(CGPoint)point withEvent:(UIEvent *)event {
    return [super hitTest:point withEvent:event] ? self : nil;
}

- (void)activateButton:(UIButton *)button {
    if (self.held[@(button.tag)] || button.hidden) return;
    int key = (hp3 ? hp3Keys : hp2 ? hp2Keys : keys)[button.tag];
    Send(key, YES);
    Send(key, NO);
}

- (void)styleButton:(NSUInteger)index {
    UIButton *button = self.buttons[index];
    static NSDictionary<NSString *,NSString *> *symbols;
    static dispatch_once_t once;
    dispatch_once(&once, ^{
        symbols = @{@"Menu":@"line.3.horizontal", @"Look":@"eye.fill", @"Map":@"map.fill",
                    @"Skip":@"forward.end.fill", @"Use":@"hand.tap.fill", @"Broom boost":@"wind",
                    @"Walk":@"figure.walk", @"Potion":@"flask.fill", @"Jump":@"arrow.up",
                    @"Cast":@"wand.and.stars"};
    });
    BOOL primary = index == 5;
    UIButtonConfiguration *config = ControlAppearance(primary);
    CGFloat size = index < 3 ? 18 : (self.laptop ? 23 : 21);
    UIImageSymbolConfiguration *symbol = [UIImageSymbolConfiguration configurationWithPointSize:size
        weight:UIImageSymbolWeightSemibold];
    UIImage *image = [UIImage systemImageNamed:symbols[button.accessibilityLabel] withConfiguration:symbol];
    if (!image && [button.accessibilityLabel isEqualToString:@"Potion"])
        image = [UIImage systemImageNamed:@"cross.fill" withConfiguration:symbol];
    // Prominent glass can override the foreground tint with white on gold.
    if (primary) image = [image imageWithTintColor:config.baseForegroundColor renderingMode:UIImageRenderingModeAlwaysOriginal];
    if (image) config.image = image;
    else config.title = button.accessibilityLabel;
    button.configuration = config;
}

- (void)setDirection:(CGPoint)p {
    CGFloat r = self.ring.bounds.size.width * 0.5;
    // UIKit can release touches before the first layout or between displays.
    if (r <= 0) {
        if (_horizontal) Send(_horizontal, NO);
        if (_vertical) Send(_vertical, NO);
        _horizontal = _vertical = 0;
        return;
    }
    CGFloat x = p.x - self.ring.center.x, y = p.y - self.ring.center.y;
    CGFloat scale = r * 0.62 / MAX(r * 0.62, hypot(x,y));
    self.knob.center = CGPointMake(self.ring.center.x+x*scale, self.ring.center.y+y*scale);
    // As in HP2, the spare function keys strafe and steer the broom.
    // The PC arrow bindings also rotate the camera.
    int horizontal = fabs(x*scale) < r*0.21 ? 0 : x < 0 ? SDLK_F13 : SDLK_F14;
    int vertical = fabs(y*scale) < r*0.21 ? 0 : y < 0 ? SDLK_UP : SDLK_DOWN;
    if (hp3) {
        if (horizontal) horizontal = x < 0 ? SDLK_A : SDLK_D;
        if (vertical) vertical = y < 0 ? SDLK_W : SDLK_S;
    }
    if (horizontal != _horizontal) {
        if (_horizontal) Send(_horizontal, NO);
        if (horizontal) Send(horizontal, YES);
        _horizontal = horizontal;
    }
    if (vertical != _vertical) {
        if (_vertical) Send(_vertical, NO);
        if (vertical) Send(vertical, YES);
        _vertical = vertical;
    }
}

- (CGRect)targetForButton:(UIButton *)button {
    CGFloat padding = button.tag >= 3 ? self.actionPadding : 0;
    return CGRectInset(button.frame, -padding, -padding);
}

- (void)touchesBegan:(NSSet<UITouch *> *)touches withEvent:(UIEvent *)event {
    [self setLowerAlpha:1];
    for (UITouch *touch in touches) {
        CGPoint p = [touch locationInView:self];
        NSUInteger index = [self.buttons indexOfObjectPassingTest:^BOOL(UIButton *label, NSUInteger i, BOOL *stop) {
            return !label.hidden && CGRectContainsPoint([self targetForButton:label], p);
        }];
        if (index != NSNotFound) {
            if (self.held[@(index)]) continue;
            self.held[@(index)] = touch;
            if (index == 5) {
                self.castAnchor = p;
                self.aiming = NO;
            }
            self.buttons[index].highlighted = YES;
            Send((hp3 ? hp3Keys : hp2 ? hp2Keys : keys)[index], YES);
        } else if (!self.ring.hidden && CGRectContainsPoint(CGRectInset(self.ring.frame,-18,-18),p)) {
            if (self.stick) continue;
            self.stick = touch;
            [self setDirection:p];
        } else if (!self.look) {
            // Ignore look gestures that start at a system edge. Never intercept
            // or change the system gesture recognizers or their deferral policy.
            CGRect screen = self.bounds;
            if (p.y < 16 || p.y > CGRectGetMaxY(screen) - 18 ||
                (p.y < 32 && p.x > CGRectGetMaxX(screen) - 100)) continue;
            self.lookAnchor = p;
            self.looking = NO;
            self.look = touch;
        }
    }
}

- (void)touchesMoved:(NSSet<UITouch *> *)touches withEvent:(UIEvent *)event {
    for (UITouch *touch in touches) {
        CGPoint p = [touch locationInView:self];
        if (touch == self.stick) {
            [self setDirection:p];
            continue;
        }
        BOOL cast = touch == self.held[@5];
        if (touch != self.look && !cast) continue;
        CGPoint anchor = cast ? self.castAnchor : self.lookAnchor;
        CGFloat dx = p.x - anchor.x, dy = p.y - anchor.y;
        CGFloat distance = hypot(dx, dy);
        // Ignore initial contact jitter, then accumulate small, deliberate moves.
        CGFloat slop = (cast ? self.aiming : self.looking) ? 0 : 3;
        if (distance < MAX(slop, 0.6)) continue;
        if (cast) {
            self.castAnchor = p;
            self.aiming = YES;
        } else {
            self.lookAnchor = p;
            self.looking = YES;
        }
        CGFloat scale = self.lookScale * (1 - slop / distance);
        _delta.x += dx * scale;
        _delta.y += dy * scale * self.pitchSign;
    }
}

- (void)release:(NSSet<UITouch *> *)touches {
    if (!touches || (!hp3 && ((self.look && [touches containsObject:self.look]) ||
        (self.held[@5] && [touches containsObject:self.held[@5]])))) {
        self.delta = CGPointZero;
    }
    if (!touches || (self.stick && [touches containsObject:self.stick])) {
        self.stick = nil;
        [self setDirection:self.ring.center];
    }
    if (!touches || (self.look && [touches containsObject:self.look])) self.look = nil;
    for (NSNumber *index in self.held.allKeys) {
        if (touches && ![touches containsObject:self.held[index]]) continue;
        Send((hp3 ? hp3Keys : hp2 ? hp2Keys : keys)[index.unsignedIntegerValue], NO);
        self.buttons[index.unsignedIntegerValue].highlighted = NO;
        [self.held removeObjectForKey:index];
    }
    if (!touches) {
        self.sampledAt = 0;
        pressedKeys = heldKeys = 0;
    }
    [self scheduleDimming];
}
- (void)resign:(NSNotification *)note { [self release:nil]; }
- (void)touchesEnded:(NSSet *)touches withEvent:(UIEvent *)event { [self release:touches]; }
- (void)touchesCancelled:(NSSet *)touches withEvent:(UIEvent *)event {
    [self release:touches];
    if (hp3) {
        pressedKeys &= heldKeys;
        self.delta = CGPointZero;
    }
}
@end

void InstallControls(UIView *view) {
    Pad *controls = [[Pad alloc] initWithFrame:view.bounds];
    controls.translatesAutoresizingMaskIntoConstraints = NO;
    [view addSubview:controls];
    [NSLayoutConstraint activateConstraints:@[
        [controls.topAnchor constraintEqualToAnchor:view.topAnchor],
        [controls.bottomAnchor constraintEqualToAnchor:view.bottomAnchor],
        [controls.leadingAnchor constraintEqualToAnchor:view.leadingAnchor],
        [controls.trailingAnchor constraintEqualToAnchor:view.trailingAnchor]
    ]];
    pad = controls;
    [NSNotificationCenter.defaultCenter addObserver:controls selector:@selector(resign:)
        name:UIApplicationWillResignActiveNotification object:nil];
}
void ReleaseControls(void) { [pad release:nil]; }
void ApplyControlSettings(BOOL hidden) {
    NSUserDefaults *settings = NSUserDefaults.standardUserDefaults;
    ReleaseControls();
    pad.hidden = hidden;
    pad.lookScale = [settings objectForKey:@"LookSpeed"] ? [settings doubleForKey:@"LookSpeed"] : 2;
    pad.pitchSign = [settings boolForKey:@"InvertLook"] ? -1 : 1;
    pad.keepVisible = [settings boolForKey:@"KeepVisible"];
    [NSObject cancelPreviousPerformRequestsWithTarget:pad selector:@selector(dim) object:nil];
    [pad setLowerAlpha:1];
    [pad scheduleDimming];
}
// Pass the visible corner of the actual game panel in normalized coordinates.
// The canvas may use a different resolution from the UIKit view.
void collection_health_origin(float *x, float *y) {
    CGRect field = pad.field;
    CGRect safe = CGRectIntersection(field, pad.safeAreaLayoutGuide.layoutFrame);
    *x = *y = 0;
    if (CGRectIsEmpty(safe)) return;
    // The inside screen can have rounded corners even with zero safe insets.
    CGFloat margin = MIN(24, CGRectGetHeight(field) * 0.055);
    *x = MAX(margin, CGRectGetMinX(safe) - CGRectGetMinX(field)) / CGRectGetWidth(field);
    *y = MAX(margin, CGRectGetMinY(safe) - CGRectGetMinY(field)) / CGRectGetHeight(field);
}
void LayoutControls(CGRect field, CGRect controller, BOOL laptop) {
    if (pad.laptop == laptop && CGRectEqualToRect(pad.field, field) &&
        CGRectEqualToRect(pad.controller, controller)) return;
    ReleaseControls();
    pad.field = field;
    pad.controller = controller;
    pad.laptop = laptop;
    pad.deck.hidden = !laptop;
    for (NSUInteger i = 0; i < pad.buttons.count; ++i) [pad styleButton:i];
    [pad setLowerAlpha:1];
    [pad scheduleDimming];
    [pad setNeedsLayout];
}
void collection_update_controls(int playing, int tracing) {
    if (!pad || (pad.playing == playing && pad.tracing == tracing)) return;
    ReleaseControls();
    if (hp3) {
        pad.buttons[2].accessibilityLabel = playing ? @"Use" : @"Skip";
        [pad styleButton:2];
    }
    pad.playing = playing;
    pad.tracing = tracing;
    pad.ring.hidden = pad.knob.hidden = !playing;
    for (int i = 0; i < 6; ++i)
        pad.buttons[i].hidden = !playing && i != 0 && (i != 2 || tracing);
    pad.hint.text = playing ? @"Drag to look" : tracing ? @"Trace on the upper screen" : @"Tap the upper screen";
    [pad.hint sizeToFit];
    [pad setNeedsLayout];
}
static void takeLookAt(CFTimeInterval now, int *x, int *y) {
    // SDL also sees synthetic motion, including delayed events after a system
    // gesture. Only a current UIKit look or cast sample may move the camera.
    Pad *controls = pad;
    double elapsed = controls.sampledAt ? now - controls.sampledAt : 1./60.;
    controls.sampledAt = now;
    CGPoint delta = controls.delta;
    controls.delta = CGPointZero;
    double dt = MIN(1./30., MAX(1./120., elapsed));
    // Keep the original radial speed cap for pitch and spell aiming, even
    // when a second finger is doing the dragging while Cast is held.
    double limit = 850 * dt;
    double distance = hypot(delta.x, delta.y);
    double scale = limit / MAX(limit, distance);
    double turn = delta.x * scale;
    if (!controls.held[@5]) {
        // Leave fine movements linear. Double only the travel above 600
        // mouse units/sec, then clip this frame without queuing any excess.
        double speed = fabs(delta.x) / dt;
        double turnLimit = 850 * (1 + 1.25 * controls.lookScale);
        double boosted = speed + MAX(0, speed - 600);
        turn = copysign(MIN(boosted, turnLimit) * dt, delta.x);
    }
    *x = (int)round(turn);
    *y = (int)round(delta.y * scale);
}
void collection_take_look(int *x, int *y) {
    takeLookAt(CACurrentMediaTime(), x, y);
}

unsigned collection_read_hp3(int *width, int *height, int *dx, int *dy) {
    CGFloat scale = pad.traitCollection.displayScale ?: 1;
    *width = (int)round(pad.field.size.width * scale);
    *height = (int)round(pad.field.size.height * scale);
    collection_take_look(dx, dy);
    unsigned keys = heldKeys | pressedKeys;
    pressedKeys = 0;
    return keys;
}
