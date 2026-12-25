// "trip?" on a Mac: trip.html in a clear window laid over the Claude window. macOS runs this file itself:
// osascript -l JavaScript trip-mac.js <page> [the app to cover, for tests]
ObjC.import('Cocoa')
ObjC.import('CoreGraphics')
ObjC.import('WebKit')
ObjC.import('stdlib')

function run([page, owner = 'Claude']) {
  const app = $.NSApplication.sharedApplication
  app.setActivationPolicy($.NSApplicationActivationPolicyAccessory) // no Dock icon

  const tall = $.NSScreen.screens.objectAtIndex(0).frame.size.height
  const whole = $.NSScreen.mainScreen.frame
  // Where the app's front window is. Undefined once it is closed, minimized or on another desktop.
  const find = () => {
    const only = $.kCGWindowListOptionOnScreenOnly | $.kCGWindowListExcludeDesktopElements
    const all = ObjC.deepUnwrap(ObjC.castRefToObject($.CGWindowListCopyWindowInfo(only, 0)))
    const b = all.find(w => w.kCGWindowOwnerName === owner && w.kCGWindowLayer === 0 && w.kCGWindowBounds.Height > 200)?.kCGWindowBounds
    return b && $.NSMakeRect(b.X, tall - b.Y - b.Height, b.Width, b.Height) // macOS counts these from the top, windows from the bottom
  }
  const found = find()
  let frame = found ?? whole

  // A window without a frame refuses the keyboard unless told otherwise, and Esc needs it.
  ObjC.registerSubclass({
    name: 'TripWindow',
    superclass: 'NSWindow',
    methods: { canBecomeKeyWindow: () => true }, // naming its types here stops Intel Macs, where a yes or no is stored differently
  })
  const win = $.TripWindow.alloc.initWithContentRectStyleMaskBackingDefer(frame, $.NSWindowStyleMaskBorderless, $.NSBackingStoreBuffered, false)
  win.opaque = false
  win.backgroundColor = $.NSColor.clearColor
  win.hasShadow = false
  win.collectionBehavior = $.NSWindowCollectionBehaviorMoveToActiveSpace | $.NSWindowCollectionBehaviorFullScreenAuxiliary
  const web = $.WKWebView.alloc.initWithFrameConfiguration(win.contentView.bounds, $.WKWebViewConfiguration.alloc.init)
  web.autoresizingMask = $.NSViewWidthSizable | $.NSViewHeightSizable
  web.setValueForKey($.NSNumber.numberWithBool(false), 'drawsBackground')
  if (found) {
    web.wantsLayer = true
    web.layer.cornerRadius = 10
    web.layer.masksToBounds = true
  }
  win.contentView.addSubview(web)
  const url = $.NSURL.fileURLWithPath(page)
  web.loadFileURLAllowingReadAccessToURL(url, url)

  const js = text => web.evaluateJavaScriptCompletionHandler(text, (_answer, _error) => {}) // without a function here macOS stops the program
  const finish = trouble => {
    if (trouble) $.NSFileHandle.fileHandleWithStandardError.writeData($(trouble + '\n').dataUsingEncoding($.NSUTF8StringEncoding))
    $.exit(trouble ? 1 : 0)
  }
  const raise = () => {
    win.makeKeyAndOrderFront($())
    win.orderFrontRegardless
    app.activateIgnoringOtherApps(true)
  }

  let ticks = 0
  let isShown = false
  let missing = 0
  const tick = () => {
    ticks++
    const title = ObjC.unwrap(web.title) ?? ''
    if (title === 'closed') finish()
    if (title.startsWith('failed')) finish(title)
    if (!isShown) {
      if (title === 'ready') {
        isShown = true
        js("document.documentElement.style.background = 'transparent'")
        raise()
      } else if (ticks > 600) finish('failed the page did not load')
      return
    }
    if (found && ticks % 10 === 0) {
      const at = find()
      missing = at ? 0 : missing + 1
      if (missing > 2) finish() // the app went away, so the visual does too
      if (at) {
        frame = at
        win.setFrameDisplay(frame, true)
      }
      if (ObjC.unwrap($.NSWorkspace.sharedWorkspace.frontmostApplication.localizedName) === owner) raise() // back from another app
    }
    const p = $.NSEvent.mouseLocation
    if ($.NSWindow.windowNumberAtPointBelowWindowWithWindowNumber(p, 0) === win.windowNumber) {
      const isDown = Boolean($.NSEvent.pressedMouseButtons & 1)
      js(`point(${p.x - frame.origin.x}, ${frame.size.height - (p.y - frame.origin.y)}, ${isDown})`)
    }
  }
  ObjC.registerSubclass({
    name: 'TripClock',
    methods: { 'tick:': { types: ['void', ['id']], implementation: tick } },
  })
  $.NSTimer.scheduledTimerWithTimeIntervalTargetSelectorUserInfoRepeats(1 / 30, $.TripClock.alloc.init, 'tick:', $(), true)
  app.run
}
