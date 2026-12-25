// 브라우저에 시키는 일. Web.cs가 부른다.
mergeInto(LibraryManager.library, {
  PageWatch__deps: ['$WEBAudio'],
  PageWatch: function (left) {
    var held = false;
    document.addEventListener('visibilitychange', function () {
      var audio = WEBAudio.audioContext;
      if (document.visibilityState === 'hidden') {
        // 놀이는 멎었는데 음악만 흐르지 않게 한다
        if (audio && audio.state === 'running') {
          held = true;
          audio.suspend();
        }
        {{{ makeDynCall('v', 'left') }}}();
      } else if (held) {
        held = false;
        audio.resume();
      }
    });
    // 닫힐 때 pagehide만 알리는 브라우저가 있다. 가려 둔 채로 닫을 때 다시 적으면 가려 둔 동안이 사라진다
    window.addEventListener('pagehide', function () { if (document.visibilityState !== 'hidden') {{{ makeDynCall('v', 'left') }}}(); });
    // 전체 화면에서도 Esc가 놀이로 오게 한다. 길게 누르면 브라우저가 전체 화면을 닫는다
    document.addEventListener('fullscreenchange', function () {
      if (document.fullscreenElement && navigator.keyboard && navigator.keyboard.lock) navigator.keyboard.lock(['Escape']).catch(function () { });
    });
  },

  PageHears__deps: ['$WEBAudio'],
  PageHears: function () {
    return WEBAudio.audioContext && WEBAudio.audioContext.state === 'running' ? 1 : 0;
  },

  PageFull: function (on) {
    Module.SetFullscreen(on);
  },

  // 유니티는 이 배율을 프레임마다 다시 읽어 캔버스의 칸 수를 맞춘다
  PageCells: function (most) {
    Object.defineProperty(Module, 'devicePixelRatio', { configurable: true, get: function () {
      var ratio = window.devicePixelRatio || 1, lake = Module.canvas;
      return most > 0 ? Math.min(ratio, Math.sqrt(most / (lake.clientWidth * lake.clientHeight))) : ratio;
    } });
  },

  // 웹의 소리는 눌러 담는 동안 첫머리 30ms가 상하고 끝에 빈칸이 붙는다. 그대로 되풀이하면 한 바퀴마다 툭 끊긴다.
  // 상한 데를 지나 끝자락과 가장 닮은 자리를 찾아 둘을 겹쳐 잇고, 되풀이는 그 자리로 돌아오게 한다
  PageMend__deps: ['$WEBAudio'],
  PageMend: function () {
    var audio = WEBAudio.audioContext;
    if (!audio) return;
    var seams = new WeakMap(), make = audio.createBufferSource;
    function mend(buffer) {
      var rate = buffer.sampleRate, blend = Math.round(rate * 0.05), from = 0, least = Infinity, ways = [], c, i, k;
      // 되풀이하는 소리는 모두 길이가 0.1초로 나누어떨어진다
      var end = Math.min(buffer.length, Math.round(Math.floor(buffer.duration * 10 + 0.001) * rate / 10)), tail = end - blend;
      for (c = 0; c < buffer.numberOfChannels; c++) ways.push(buffer.getChannelData(c));
      for (k = Math.round(rate * 0.08); k < rate * 0.12; k += 6) {
        var apart = 0;
        for (c = 0; c < ways.length; c++) for (i = 0; i < blend; i += 6) apart += Math.pow(ways[c][tail + i] - ways[c][k - blend + i], 2);
        if (apart < least) { least = apart; from = k; }
      }
      var both = 0, old = 0, now = 0;
      for (c = 0; c < ways.length; c++) for (i = 0; i < blend; i++) {
        var x = ways[c][tail + i], y = ways[c][from - blend + i];
        both += x * y;
        old += x * x;
        now += y * y;
      }
      // 닮은 소리일수록 겹친 데가 커지므로 그만큼 누른다
      var alike = Math.max(0, both / Math.sqrt(old * now + 1e-20));
      for (i = 0; i < blend; i++) {
        var out = Math.cos(i / blend * Math.PI / 2), into = Math.sin(i / blend * Math.PI / 2), even = 1 / Math.sqrt(1 + 2 * alike * out * into);
        for (c = 0; c < ways.length; c++) ways[c][tail + i] = (ways[c][tail + i] * out + ways[c][from - blend + i] * into) * even;
      }
      return { from: from / rate, to: end / rate };
    }
    audio.createBufferSource = function () {
      var node = make.call(audio), start = node.start, sound = null;
      // 건네는 순간 소리를 베껴 가는 브라우저가 있다. 이음매를 이은 뒤에 건네도록 틀 때까지 쥐고 있는다
      Object.defineProperty(node, 'buffer', { configurable: true, get: function () { return sound; }, set: function (given) { sound = given; } });
      node.start = function (when, offset) {
        var seam = null;
        if (node.loop && sound && sound.duration > 5) {
          seam = seams.get(sound);
          if (!seam) seams.set(sound, seam = mend(sound));
        }
        delete node.buffer;
        node.buffer = sound;
        if (seam) {
          node.loopStart = seam.from;
          node.loopEnd = seam.to;
          // 유니티는 튼 뒤에 되풀이할 구간을 소리 전체로 다시 적는다. 그 말은 흘려듣는다
          Object.defineProperty(node, 'loopStart', { get: function () { return seam.from; }, set: function () { } });
          Object.defineProperty(node, 'loopEnd', { get: function () { return seam.to; }, set: function () { } });
        }
        start.call(node, when, offset);
      };
      return node;
    };
  },

  PageMuffle__deps: ['$WEBAudio'],
  PageMuffle: function (hz) {
    var audio = WEBAudio.audioContext;
    if (!audio) return;
    if (!WEBAudio.lakeWater) {
      var water = audio.createBiquadFilter();
      water.type = 'lowpass';
      water.connect(audio.destination);
      // 유니티는 소리마다 destination에 곧바로 잇는다. 그 자리에 물을 끼운다
      Object.defineProperty(audio, 'destination', { value: water });
      WEBAudio.lakeWater = water;
    }
    hz = Math.min(hz, audio.sampleRate / 2);
    if (WEBAudio.lakeWater.frequency.value !== hz) WEBAudio.lakeWater.frequency.value = hz;
  },

  // 유니티의 그림은 아래 줄부터 담겨 있다. 뒤집어 놓고 브라우저에게 PNG로 눌러 담게 한 뒤 내려받는다
  PageGive: function (name, pixels, wide, high) {
    name = UTF8ToString(name);
    try {
      var sheet = document.createElement('canvas'), pen = sheet.getContext('2d'), row = wide * 4;
      sheet.width = wide;
      sheet.height = high;
      var paper = pen.createImageData(wide, high), to = paper.data;
      for (var y = 0; y < high; y++) to.set(HEAPU8.subarray(pixels + (high - 1 - y) * row, pixels + (high - y) * row), y * row);
      for (var i = 3; i < to.length; i += 4) to[i] = 255;
      pen.putImageData(paper, 0, 0);
      sheet.toBlob(function (file) {
        if (!file) return;
        var link = document.createElement('a');
        link.download = name;
        link.href = URL.createObjectURL(file);
        link.click();
        setTimeout(function () { URL.revokeObjectURL(link.href); }, 60000);
      }, 'image/png');
      return 1;
    } catch (e) {
      return 0;
    }
  },

  PageRead: function (key) {
    var text = null;
    try { text = localStorage.getItem(UTF8ToString(key)); } catch (e) { }
    if (text === null) return 0;
    var size = lengthBytesUTF8(text) + 1, at = _malloc(size);
    stringToUTF8(text, at, size);
    return at;
  },

  PageWrite: function (key, text) {
    try {
      localStorage.setItem(UTF8ToString(key), UTF8ToString(text));
      return 1;
    } catch (e) {
      return 0;
    }
  },

  PageErase: function (key) {
    try { localStorage.removeItem(UTF8ToString(key)); } catch (e) { }
  }
});
