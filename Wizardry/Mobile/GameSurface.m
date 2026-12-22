#import <UIKit/UIKit.h>
extern UIButtonConfiguration *ControlAppearance(BOOL primary);
extern void InstallControls(UIView *);
extern void ReleaseControls(void);
extern void ApplyControlSettings(BOOL hidden);
extern void LayoutControls(CGRect field, CGRect controller, BOOL laptop);

// The UIKit scene owns rotation and display transitions. Keep the SDL
// controller as a child so its viewDidLayoutSubviews reports the actual
// drawable bounds to the engine on both screens of a folding phone.
@interface GameSurface : UIViewController
@property(nonatomic, strong) UIViewController *renderer;
@property(nonatomic) CGRect lastFrame;
@property(nonatomic) BOOL partiallyOpen;
@property(nonatomic) BOOL forceLaptop;
@property(nonatomic) BOOL refreshPending;
@property(nonatomic) int requested;
@property(nonatomic,strong) UIStackView *shortcuts;
@property(nonatomic,strong) UILabel *diagnostics;
@property(nonatomic,strong) UILabel *notice;
@end

static __weak GameSurface *activeSurface;

int collection_requested(void) {
    int request = activeSurface.requested;
    activeSurface.requested = 0;
    return request;
}

void collection_refresh(int flags, int fromMenu) {
    // Tapping a shortcut while running must not release the other hand's stick.
    if (fromMenu) ApplyControlSettings((flags & 1) != 0);
    activeSurface.forceLaptop = [NSUserDefaults.standardUserDefaults boolForKey:@"ForceLaptopLayout"];
    activeSurface.diagnostics.hidden = !(flags & 4);
    activeSurface.shortcuts.hidden = (flags & (128 | 2048 | 1)) != (128 | 2048);
    for (UIButton *button in activeSurface.shortcuts.arrangedSubviews) {
        BOOL enabled = (flags & button.tag) != 0;
        if (!button.configuration || button.selected != enabled) {
            UIButtonConfiguration *config = ControlAppearance(enabled);
            UIImage *icon = [UIImage systemImageNamed:button.tag == 256 ? @"chevron.up.2" : @"figure.run"];
            config.image = enabled ? [icon imageWithTintColor:config.baseForegroundColor renderingMode:UIImageRenderingModeAlwaysOriginal] : icon;
            button.selected = enabled;
            button.configuration = config;
        }
        button.accessibilityValue = enabled ? @"On" : @"Off";
    }
    [activeSurface.view setNeedsLayout];
}

void collection_message(int debug, const char *text) {
    UILabel *label = debug ? activeSurface.diagnostics : activeSurface.notice;
    label.text = [NSString stringWithUTF8String:text];
    label.hidden = NO;
    if (!debug) {
        [label.layer removeAllAnimations];
        label.alpha = 1;
        [UIView animateWithDuration:0.3 delay:2.5 options:UIViewAnimationOptionBeginFromCurrentState
                         animations:^{ label.alpha = 0; } completion:nil];
    }
}

@implementation GameSurface
- (void)requestSettings:(UITapGestureRecognizer *)sender {
    ReleaseControls();
    self.requested = 1;
}
- (void)toggleShortcut:(UIButton *)button {
    self.requested = (int)button.tag;
}
- (UIButton *)shortcut:(NSString *)title flag:(NSInteger)flag {
    UIButton *button = [UIButton buttonWithType:UIButtonTypeSystem];
    button.accessibilityLabel = title;
    button.overrideUserInterfaceStyle = UIUserInterfaceStyleDark;
    button.tag = flag;
    [button addTarget:self action:@selector(toggleShortcut:) forControlEvents:UIControlEventTouchUpInside];
    return button;
}
- (UILabel *)addReadout {
    UILabel *label = [UILabel new];
    label.hidden = YES;
    label.textColor = UIColor.whiteColor;
    label.backgroundColor = [UIColor.blackColor colorWithAlphaComponent:0.76];
    label.font = [UIFont monospacedSystemFontOfSize:12 weight:UIFontWeightMedium];
    label.textAlignment = NSTextAlignmentCenter;
    label.adjustsFontSizeToFitWidth = YES;
    label.minimumScaleFactor = 0.6;
    label.layer.cornerRadius = 8;
    label.clipsToBounds = YES;
    [self.view addSubview:label];
    return label;
}
- (UIInterfaceOrientationMask)supportedInterfaceOrientations {
    return UIDevice.currentDevice.userInterfaceIdiom == UIUserInterfaceIdiomPhone
        ? UIInterfaceOrientationMaskAllButUpsideDown : UIInterfaceOrientationMaskLandscape;
}
- (BOOL)prefersStatusBarHidden { return YES; }
- (UIRectEdge)preferredScreenEdgesDeferringSystemGestures { return UIRectEdgeAll; }

- (void)viewDidLoad {
    [super viewDidLoad];
    self.forceLaptop = [NSUserDefaults.standardUserDefaults boolForKey:@"ForceLaptopLayout"];
    [NSNotificationCenter.defaultCenter addObserver:self selector:@selector(refreshScene:)
        name:UISceneDidActivateNotification object:nil];
    if (@available(iOS 27.1, *)) {
        // Folding can change the division without changing the window size.
        __weak GameSurface *host = self;
        [self.view addInteraction:[[UIHingeInteraction alloc] initWithUpdateHandler:
            ^(UIHingeInteraction *interaction, UIHingeInteractionUpdate *update) {
                BOOL partial = update.hinge.status == UIHingeStatusPartiallyOpen;
                if (host.partiallyOpen != partial) {
                    host.partiallyOpen = partial;
                    [host refreshScene:nil];
                }
                [host.view setNeedsLayout];
            }]];
    }
}

// UIKit can publish the division after the hinge notification, including
// when a display change keeps the same outer bounds. Re-read it on the next
// run-loop turn as well as in the immediate layout pass.
- (void)refreshScene:(NSNotification *)note {
    if (note && note.object != self.view.window.windowScene) return;
    ReleaseControls();
    [self.view setNeedsLayout];
    if (self.refreshPending) return;
    self.refreshPending = YES;
    __weak GameSurface *host = self;
    dispatch_async(dispatch_get_main_queue(), ^{
        host.refreshPending = NO;
        [host.view setNeedsLayout];
    });
}

- (CGRect)laptopDivision {
    CGRect bounds = self.view.bounds;
    if (@available(iOS 27.1, *)) {
        // The hinge and the reserved region can update in different layout passes.
        // Use the actual seam even if UIKit has not yet activated its margins.
        for (UIViewReservedRegion *region in [self.view reservedRegionsOfKind:UIViewReservedRegionKind.divisionRegionKind
                                                                     options:UIViewReservedRegionQueryOptionsIncludeInactive]) {
            CGRect gap = region.frame;
            if (gap.size.height > gap.size.width && !self.forceLaptop) return CGRectNull;
            if ((self.forceLaptop || self.partiallyOpen) && gap.size.width > gap.size.height &&
                CGRectGetMaxX(gap) > CGRectGetMinX(bounds) && CGRectGetMinX(gap) < CGRectGetMaxX(bounds) &&
                floor(CGRectGetMinY(gap)) > CGRectGetMinY(bounds) && ceil(CGRectGetMaxY(gap)) < CGRectGetMaxY(bounds))
                return gap;
        }
    }
    // The inner screen can report hinge state before it supplies a division.
    // Leave clearance around the centre and avoid splitting the narrow cover.
    if ((self.forceLaptop || self.partiallyOpen) && MIN(bounds.size.width, bounds.size.height) >= 440)
        return CGRectMake(CGRectGetMinX(bounds), CGRectGetMidY(bounds) - 10, bounds.size.width, 20);
    return CGRectNull;
}

- (void)viewSafeAreaInsetsDidChange {
    [super viewSafeAreaInsetsDidChange];
    [self.view setNeedsLayout];
}

- (void)viewWillTransitionToSize:(CGSize)size withTransitionCoordinator:(id<UIViewControllerTransitionCoordinator>)coordinator {
    ReleaseControls();
    [super viewWillTransitionToSize:size withTransitionCoordinator:coordinator];
    [coordinator animateAlongsideTransition:nil completion:^(id<UIViewControllerTransitionCoordinatorContext> context) {
        [self.view setNeedsLayout];
    }];
}

- (void)viewDidLayoutSubviews {
    [super viewDidLayoutSubviews];
    CGRect frame = self.view.bounds;
    if (!self.renderer || CGRectIsEmpty(frame)) return;
    CGRect gap = [self laptopDivision];
    // A tall phone has no physical seam. Keep the Duo's squarer inner
    // display on the hinge path and reserve the top safe inset for the camera.
    BOOL portrait = CGRectIsNull(gap) && UIDevice.currentDevice.userInterfaceIdiom == UIUserInterfaceIdiomPhone
        && frame.size.height >= frame.size.width * 1.6;
    BOOL laptop = portrait || !CGRectIsNull(gap);
    CGRect controls = frame;
    if (portrait) {
        CGFloat middle = floor(CGRectGetMidY(frame));
        frame.origin.y += self.view.safeAreaInsets.top;
        frame.size.height = middle - frame.origin.y;
        controls.size.height = CGRectGetMaxY(controls) - middle;
        controls.origin.y = middle;
    } else if (laptop) {
        frame.size.height = floor(CGRectGetMinY(gap)) - CGRectGetMinY(frame);
        controls.size.height = CGRectGetMaxY(controls) - ceil(CGRectGetMaxY(gap));
        controls.origin.y = ceil(CGRectGetMaxY(gap));
    } else if (frame.size.height > frame.size.width) {
        CGFloat height = floor(frame.size.width * 0.75);
        frame.origin.y += (frame.size.height - height) / 2;
        frame.size.height = height;
        controls = frame;
    }
    UIView *metal = self.renderer.view;
    if (!CGRectEqualToRect(self.lastFrame, frame)) {
        ReleaseControls();
        self.lastFrame = frame;
        NSLog(@"Collection layout %@ controls %@ (%@)", NSStringFromCGRect(frame),
              NSStringFromCGRect(controls), portrait ? @"portrait" : laptop ? @"laptop" : @"overlay");
    }
    CGFloat scale = self.view.traitCollection.displayScale ?: 1;
    if (!CGRectEqualToRect(metal.frame, frame) || metal.layer.contentsScale != scale) {
        metal.frame = frame;
        metal.layer.contentsScale = scale;
        [metal setNeedsLayout];
        [metal layoutIfNeeded];
    }
    LayoutControls(frame, controls, laptop);
    // Keep the extra buttons on the controller half, clear of Menu, Map and Use.
    self.shortcuts.frame = CGRectMake(CGRectGetMidX(controls) - 60,
        MAX(CGRectGetMinY(controls), self.view.safeAreaInsets.top) + (laptop ? 88 : 56), 120, 44);
    CGFloat width = MIN(480, frame.size.width - 32);
    self.diagnostics.frame = CGRectMake(CGRectGetMidX(frame) - width / 2,
        MAX(CGRectGetMinY(frame), self.view.safeAreaInsets.top) + (laptop ? 8 : 106), width, 24);
    self.notice.frame = CGRectMake(CGRectGetMidX(frame) - width / 2, CGRectGetMidY(frame) - 18, width, 36);
}
@end


// SDL3 already supplies a scene-backed window. Host its Metal controller
// inside that same window, keeping input and drawable coordinates together.
int collection_attach(void *pointer) {
    UIWindow *window = (__bridge UIWindow *)pointer;
    UIViewController *renderer = window.rootViewController;
    if (!renderer || ![renderer.view.layer isKindOfClass:CAMetalLayer.class]) return 0;
    GameSurface *surface = [GameSurface new];
    surface.view.backgroundColor = UIColor.blackColor;
    surface.renderer = renderer;
    window.rootViewController = surface;
    [surface addChildViewController:renderer];
    renderer.view.autoresizingMask = UIViewAutoresizingNone;
    [surface.view addSubview:renderer.view];
    [renderer didMoveToParentViewController:surface];
    InstallControls(surface.view);
    activeSurface = surface;
    surface.diagnostics = [surface addReadout];
    surface.notice = [surface addReadout];
    surface.shortcuts = [[UIStackView alloc] initWithArrangedSubviews:@[
        [surface shortcut:@"Super Jump" flag:256], [surface shortcut:@"Fast Run" flag:512]]];
    surface.shortcuts.distribution = UIStackViewDistributionFillEqually;
    surface.shortcuts.spacing = 8;
    surface.shortcuts.hidden = YES;
    [surface.view addSubview:surface.shortcuts];
    // The parent receives the gesture from either display, even when Pad is hidden.
    UITapGestureRecognizer *tap = [[UITapGestureRecognizer alloc] initWithTarget:surface action:@selector(requestSettings:)];
    tap.numberOfTouchesRequired = 3;
    [surface.view addGestureRecognizer:tap];
    [window makeKeyAndVisible];
    [surface.view setNeedsLayout];
    [window layoutIfNeeded];
    [surface.view layoutIfNeeded];
    return 1;
}

// Releasing SDL's Metal view restores its original controller as the
// window root. UIKit requires that it no longer be a child at that point.
void collection_detach(void *pointer) {
    UIWindow *window = (__bridge UIWindow *)pointer;
    if (![window.rootViewController isKindOfClass:GameSurface.class]) return;
    GameSurface *surface = (GameSurface *)window.rootViewController;
    UIViewController *renderer = surface.renderer;
    // SDL 3.4.16 normally unregisters these in its controller's dealloc.
    // UIKit may retain that controller after SDL_DestroyWindow. A keyboard
    // notification on scene deactivation would dereference the freed window.
    NSNotificationCenter *center = NSNotificationCenter.defaultCenter;
    for (NSNotificationName name in @[UIKeyboardWillShowNotification, UIKeyboardDidShowNotification,
            UIKeyboardWillHideNotification, UIKeyboardDidHideNotification, UITextFieldTextDidChangeNotification])
        [center removeObserver:renderer name:name object:nil];
    ReleaseControls();
    activeSurface = nil;
    surface.renderer = nil;
    [renderer willMoveToParentViewController:nil];
    [renderer.view removeFromSuperview];
    [renderer removeFromParentViewController];
    renderer.view.autoresizingMask = UIViewAutoresizingFlexibleWidth | UIViewAutoresizingFlexibleHeight;
    window.rootViewController = renderer;
}
