class KozynaxPlayer extends AudioWorkletProcessor {
  constructor() {
    super();
    this.queue = [];
    this.offset = 0;
    this.buffered = 0;
    this.port.onmessage = (event) => {
      const samples = event.data;
      const maxBuffered = sampleRate / 50 * 8;
      if (this.buffered > maxBuffered)
        return;
      this.queue.push(samples);
      this.buffered += samples.length / 2;
      this.port.postMessage(this.buffered);
    };
  }

  process(_inputs, outputs) {
    const output = outputs[0];
    const left = output[0];
    const right = output[1] || output[0];
    for (let i = 0; i < left.length; i++) {
      if (this.queue.length === 0) {
        left[i] = 0;
        right[i] = 0;
        continue;
      }
      const chunk = this.queue[0];
      left[i] = chunk[this.offset] / 32768;
      right[i] = chunk[this.offset + 1] / 32768;
      this.offset += 2;
      this.buffered--;
      if (this.offset >= chunk.length) {
        this.queue.shift();
        this.offset = 0;
      }
    }
    this.port.postMessage(this.buffered);
    return true;
  }
}

registerProcessor('kozynax-player', KozynaxPlayer);
