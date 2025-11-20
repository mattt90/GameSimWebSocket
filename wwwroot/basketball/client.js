const ws = new WebSocket(`ws://${location.host}/basketball/ws`);
ws.onmessage = evt => {
  console.log('raw JSON', evt.data);
}