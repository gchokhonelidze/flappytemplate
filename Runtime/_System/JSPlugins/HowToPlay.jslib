var HowToPlayLib = {
	// The how-to-play dialog, drawn by the page over the canvas rather than by Unity: the slides are html
	// written in the admin panel, and a canvas has no way to lay that out.
	//
	// A native <dialog> opened with showModal sits in the browser's top layer, makes the rest of the page
	// inert - the canvas included, so it cannot hold the keyboard behind the dialog - and closes on Esc.
	//
	// Each slide is written into an iframe with a sandbox and no allow-scripts or allow-same-origin. The
	// admin panel previews the same html the same way, and for the same reason: it is trusted enough to
	// publish and not trusted enough to run on a page that holds the player's session. Popups are allowed so
	// that a link in a slide can open, and they escape the sandbox so that the page it opens works normally.
	$HowToPlayModal: {
		objectName: "",
		dialog: null,
		frame: null,
		heading: null,
		closeButton: null,
		previous: null,
		next: null,
		dots: null,
		more: null,
		slides: [],
		labels: {},
		rtl: false,
		index: 0,
		// By slide id: whether the long form is showing, and whether it has been asked for and not arrived.
		showing: {},
		waiting: {},
		openedAt: 0,

		instance: function () {
			return window.MyGameInstance || window.unityInstance || window.gameInstance;
		},

		// Back into C#, through the same route the socket's packets take.
		sendToUnity: function (method, value) {
			var game = HowToPlayModal.instance();
			if (game && typeof game.SendMessage === "function") {
				game.SendMessage(HowToPlayModal.objectName, method, value);
			} else if (typeof SendMessage === "function") {
				SendMessage(HowToPlayModal.objectName, method, value);
			} else {
				console.warn("HowToPlay.jslib: Unity instance not found.");
			}
		},

		escape: function (text) {
			return String(text == null ? "" : text)
				.replace(/&/g, "&amp;")
				.replace(/</g, "&lt;")
				.replace(/>/g, "&gt;")
				.replace(/"/g, "&quot;")
				.replace(/'/g, "&#39;");
		},

		// The same test the web front's slide makes, so a slide reads the same on both. The flag is honoured
		// as well for the long form, which is the one field it describes.
		looksLikeHtml: function (text) {
			return /^\s*<[a-zA-Z][\s\S]*>/.test(text);
		},

		block: function (text, isHtml, className) {
			if (isHtml || HowToPlayModal.looksLikeHtml(text)) {
				return '<div class="' + className + '">' + text + "</div>";
			}
			return '<div class="' + className + ' plain">' + HowToPlayModal.escape(text) + "</div>";
		},

		// The whole document of one slide. Links get a base target, since a frame with no top navigation
		// could not follow one any other way.
		slidePage: function (slide) {
			var image = slide["ImageUrl"];
			var title = slide["Title"];
			var content = slide["Content"];
			var body = "";

			if (image) {
				body += '<img class="hero" alt="" src="' + HowToPlayModal.escape(image) + '">';
			}
			if (title) {
				body += "<h3>" + HowToPlayModal.escape(title) + "</h3>";
			}
			body += HowToPlayModal.block(slide["Preview"] || "", false, "preview");
			if (content && HowToPlayModal.showing[slide["Id"]]) {
				body += HowToPlayModal.block(content, !!slide["IsHtml"], "content");
			}

			return (
				'<!doctype html><html dir="' + (HowToPlayModal.rtl ? "rtl" : "ltr") + '"><head><meta charset="utf-8">' +
				'<base target="_blank"><style>' +
				":root{color-scheme:dark}" +
				"html,body{margin:0;background:#020202;color:#fff}" +
				"body{padding:0 4px 8px;font:14px/1.5 -apple-system,BlinkMacSystemFont,'Segoe UI',Roboto,Helvetica,Arial,sans-serif;overflow-wrap:break-word}" +
				"img,svg,video{max-width:100%;height:auto}" +
				"table{max-width:100%}" +
				"a{color:#90e49a}" +
				"h3{margin:0 0 12px;font-size:16px}" +
				".hero{display:block;margin:0 auto 12px;border-radius:12px}" +
				".content{margin-top:12px}" +
				".plain{white-space:pre-wrap}" +
				(HowToPlayModal.accent ? "html,body{background:#202126;color:#c1c3ca;scrollbar-width:none}::-webkit-scrollbar{display:none}h3,strong,a{color:" + HowToPlayModal.accent + "}body{font-family:'DM Sans',system-ui,sans-serif}" : "") +
				"</style></head><body>" + body + "</body></html>"
			);
		},

		style: function () {
			if (document.getElementById("htp-style")) {
				return;
			}
			var style = document.createElement("style");
			style.id = "htp-style";
			style.textContent =
				"dialog.htp{box-sizing:border-box;width:min(875px,calc(100% - 44px));max-width:none;" +
				"height:min(590px,calc(var(--app-h,100dvh) - 60px));max-height:none;padding:12px;border:0;border-radius:12px;" +
				"background:#020202;color:#fff;font:14px/1.3 -apple-system,BlinkMacSystemFont,'Segoe UI',Roboto,Helvetica,Arial,sans-serif;touch-action:auto;outline:none}" +
				"dialog.htp[open]{display:flex;flex-direction:column;gap:10px}" +
				"dialog.htp::backdrop{background:rgba(0,0,0,.6)}" +
				".htp-head,.htp-foot{flex:none;display:flex;align-items:center;gap:8px}" +
				".htp-foot{flex-direction:column;align-items:stretch}" +
				".htp-head h2{flex:1;min-width:0;margin:0;font-size:18px;font-weight:600}" +
				".htp-frame{flex:1;min-height:0;width:100%;border:0;background:#020202}" +
				".htp-pager{flex:1;min-width:0;display:flex;align-items:center;justify-content:center;gap:6px}" +
				".htp button{appearance:none;border:0;padding:0;margin:0;background:none;color:inherit;font:inherit;cursor:pointer;touch-action:manipulation}" +
				".htp button:focus{outline:none}" +
				".htp button:focus-visible{outline:2px solid #90e49a;outline-offset:2px}" +
				".htp .htp-icon{flex:none;width:32px;height:32px;border-radius:8px;background:#1b1b1b;font-size:20px;line-height:32px;text-align:center}" +
				".htp .htp-icon:disabled{opacity:.3;cursor:default}" +
				".htp .htp-dot{flex:none;width:24px;height:8px;border-radius:4px;background:#444}" +
				".htp .htp-dot.on{background:#90e49a}" +
				".htp .htp-more{flex:none;align-self:center;padding:6px 4px;white-space:nowrap}" +
				".htp .htp-more:disabled{opacity:.5;cursor:default}" +
				".htp[dir=rtl] .htp-flip{transform:scaleX(-1)}" +
				"dialog.htp.classic{width:min(690px,100% - 24px);height:min(680px,100dvh - 26px);background:#202126;color:#f0f1f3;border-radius:24px;padding:21px clamp(16px,4vw,24px);font-family:'DM Sans',system-ui,sans-serif;scrollbar-width:none}" +
				"dialog.htp.classic::backdrop{background:#08090f91;backdrop-filter:blur(5px)}" +
				".htp.classic h2{font-size:22px;letter-spacing:-.035em}.htp.classic .htp-icon{background:#35363d;width:34px;height:34px;border-radius:50%}" +
				".htp.classic .htp-frame{background:#202126}.htp.classic .htp-dot.on{background:var(--accent)}.htp.classic button:focus-visible{outline-color:var(--accent)}" +
				".htp.classic button{transition:filter .16s,scale .12s}.htp.classic button:enabled:hover{filter:brightness(1.2)}.htp.classic button:enabled:active{scale:.94}";
			document.head.appendChild(style);
		},

		button: function (className, text, onClick) {
			var button = document.createElement("button");
			button.type = "button";
			button.className = className;
			button.textContent = text;
			button.addEventListener("click", onClick);
			return button;
		},

		build: function () {
			if (HowToPlayModal.dialog) {
				return;
			}
			HowToPlayModal.style();

			var dialog = document.createElement("dialog");
			dialog.className = "htp";

			var head = document.createElement("div");
			head.className = "htp-head";
			HowToPlayModal.heading = document.createElement("h2");
			HowToPlayModal.closeButton = HowToPlayModal.button("htp-icon", "×", HowToPlayModal.close);
			head.appendChild(HowToPlayModal.heading);
			head.appendChild(HowToPlayModal.closeButton);

			var frame = document.createElement("iframe");
			frame.className = "htp-frame";
			frame.setAttribute("sandbox", "allow-popups allow-popups-to-escape-sandbox");
			HowToPlayModal.frame = frame;

			var foot = document.createElement("div");
			foot.className = "htp-foot";
			var pager = document.createElement("div");
			pager.className = "htp-pager";
			HowToPlayModal.previous = HowToPlayModal.button("htp-icon htp-flip", "‹", function () {
				HowToPlayModal.go(HowToPlayModal.index - 1);
			});
			HowToPlayModal.next = HowToPlayModal.button("htp-icon htp-flip", "›", function () {
				HowToPlayModal.go(HowToPlayModal.index + 1);
			});
			HowToPlayModal.dots = document.createElement("div");
			HowToPlayModal.dots.className = "htp-pager";
			HowToPlayModal.more = HowToPlayModal.button("htp-more", "", HowToPlayModal.toggleMore);
			pager.appendChild(HowToPlayModal.previous);
			pager.appendChild(HowToPlayModal.dots);
			pager.appendChild(HowToPlayModal.next);
			foot.appendChild(pager);
			foot.appendChild(HowToPlayModal.more);

			dialog.appendChild(head);
			dialog.appendChild(frame);
			dialog.appendChild(foot);

			// Esc. Fires "close" like every other way out, which is the one place C# gets told from.
			dialog.addEventListener("close", HowToPlayModal.onClosed);

			// A press outside the box lands on the dialog itself, whose rect is the box - so it is the
			// coordinates that tell the backdrop from the padding. The first moments are ignored because a
			// tap on the canvas button opens this a frame later, and a phone's click for that tap would
			// otherwise arrive on the backdrop and shut it again.
			dialog.addEventListener("click", function (event) {
				if (event.target !== dialog || Date.now() - HowToPlayModal.openedAt < 400) {
					return;
				}
				var box = dialog.getBoundingClientRect();
				if (event.clientX < box.left || event.clientX > box.right || event.clientY < box.top || event.clientY > box.bottom) {
					HowToPlayModal.close();
				}
			});

			document.body.appendChild(dialog);
			HowToPlayModal.dialog = dialog;
		},

		current: function () {
			return HowToPlayModal.slides[HowToPlayModal.index];
		},

		renderFrame: function () {
			var slide = HowToPlayModal.current();
			if (slide) {
				HowToPlayModal.frame.srcdoc = HowToPlayModal.slidePage(slide);
			}
		},

		renderControls: function () {
			var slide = HowToPlayModal.current();
			var count = HowToPlayModal.slides.length;
			var several = count > 1;
			var id = slide ? slide["Id"] : 0;

			// The whole row rather than only its arrows, so a single slide leaves no empty line above View more.
			HowToPlayModal.previous.parentNode.style.display = several ? "" : "none";
			HowToPlayModal.previous.disabled = HowToPlayModal.index <= 0;
			HowToPlayModal.next.disabled = HowToPlayModal.index >= count - 1;
			HowToPlayModal.previous.setAttribute("aria-label", String(HowToPlayModal.index));
			HowToPlayModal.next.setAttribute("aria-label", String(HowToPlayModal.index + 2));

			HowToPlayModal.dots.textContent = "";
			if (several) {
				HowToPlayModal.slides.forEach(function (_, i) {
					var dot = HowToPlayModal.button("htp-dot" + (i === HowToPlayModal.index ? " on" : ""), "", function () {
						HowToPlayModal.go(i);
					});
					dot.setAttribute("aria-label", String(i + 1));
					HowToPlayModal.dots.appendChild(dot);
				});
			}

			var hasMore = !!(slide && slide["HasContent"]);
			HowToPlayModal.more.style.display = hasMore ? "" : "none";
			HowToPlayModal.more.disabled = !!HowToPlayModal.waiting[id];
			HowToPlayModal.more.textContent = HowToPlayModal.showing[id] && !HowToPlayModal.waiting[id]
				? HowToPlayModal.labels["ViewLess"]
				: HowToPlayModal.labels["ViewMore"];
		},

		go: function (index) {
			if (index < 0 || index >= HowToPlayModal.slides.length) {
				return;
			}
			HowToPlayModal.index = index;
			HowToPlayModal.renderFrame();
			HowToPlayModal.renderControls();
		},

		// The long form is only asked for the first time it is wanted. Most players never open it, and a
		// slide's html body can be large.
		toggleMore: function () {
			var slide = HowToPlayModal.current();
			if (!slide) {
				return;
			}
			var id = slide["Id"];
			if (HowToPlayModal.showing[id]) {
				HowToPlayModal.showing[id] = false;
			} else {
				HowToPlayModal.showing[id] = true;
				if (!slide["Content"]) {
					HowToPlayModal.waiting[id] = true;
					HowToPlayModal.renderControls();
					HowToPlayModal.sendToUnity("OnViewMore", String(id));
					return;
				}
			}
			HowToPlayModal.renderFrame();
			HowToPlayModal.renderControls();
		},

		close: function () {
			if (HowToPlayModal.dialog && HowToPlayModal.dialog.open) {
				HowToPlayModal.dialog.close();
			}
		},

		onClosed: function () {
			// Leaves nothing playing or loading behind the closed dialog.
			HowToPlayModal.frame.removeAttribute("srcdoc");

			// The canvas went inert with the rest of the page and lost the keyboard. Handed back, or the next
			// key the player presses goes nowhere.
			var canvas = (typeof Module !== "undefined" && Module["canvas"]) || document.querySelector("canvas");
			window.focus();
			if (canvas && typeof canvas.focus === "function") {
				canvas.focus();
			}

			HowToPlayModal.sendToUnity("OnClosed", "");
		},
	},

	// Shows the dialog on its first slide, or refills it if it is open already. The json is the slides and the
	// words around them, which C# has already translated.
	HowToPlayOpenJS: function (objectNamePtr, jsonPtr) {
		var data;
		try {
			data = JSON.parse(UTF8ToString(jsonPtr));
		} catch (err) {
			console.error("HowToPlay.jslib: could not read the slides: " + err.toString());
			return false;
		}

		HowToPlayModal.objectName = UTF8ToString(objectNamePtr);
		HowToPlayModal.build();

		HowToPlayModal.slides = data["Slides"] || [];
		HowToPlayModal.labels = data["Labels"] || {};
		HowToPlayModal.rtl = !!data["Rtl"];
		HowToPlayModal.index = 0;
		HowToPlayModal.showing = {};
		HowToPlayModal.waiting = {};

		var dialog = HowToPlayModal.dialog;
		HowToPlayModal.accent = /^#[0-9a-f]{6}$/i.test(data["ClassicAccent"]) ? data["ClassicAccent"] : "";
		dialog.classList.toggle("classic", !!HowToPlayModal.accent);
		dialog.style.setProperty("--accent", HowToPlayModal.accent);
		dialog.dir = HowToPlayModal.rtl ? "rtl" : "ltr";
		HowToPlayModal.heading.textContent = HowToPlayModal.labels["Title"] || "";
		HowToPlayModal.closeButton.setAttribute("aria-label", HowToPlayModal.labels["Close"] || "");

		HowToPlayModal.renderFrame();
		HowToPlayModal.renderControls();

		if (!dialog.open) {
			if (typeof dialog.showModal !== "function") {
				console.warn("HowToPlay.jslib: this browser has no <dialog>.");
				return false;
			}
			HowToPlayModal.openedAt = Date.now();
			dialog.tabIndex = -1;
			dialog.showModal();
			// showModal hands focus to the first button, which would draw a ring round the close cross for a
			// player who only pressed the "?" on the canvas. The dialog itself holds it instead, and Esc still works.
			dialog.focus();
		}
		return true;
	},

	// A slide's long form, arrived. Empty means the server had none after all, so the button goes away rather
	// than offering it again.
	HowToPlayContentJS: function (idPtr, contentPtr) {
		var id = UTF8ToString(idPtr);
		var content = UTF8ToString(contentPtr);

		HowToPlayModal.slides.forEach(function (slide) {
			if (String(slide["Id"]) !== id) {
				return;
			}
			slide["Content"] = content;
			if (!content) {
				slide["HasContent"] = false;
			}
			HowToPlayModal.waiting[slide["Id"]] = false;

			if (slide === HowToPlayModal.current()) {
				HowToPlayModal.renderFrame();
				HowToPlayModal.renderControls();
			}
		});
	},

	HowToPlayCloseJS: function () {
		HowToPlayModal.close();
	},
};

autoAddDeps(HowToPlayLib, "$HowToPlayModal");
mergeInto(LibraryManager.library, HowToPlayLib);
