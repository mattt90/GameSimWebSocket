const canvas = document.getElementById('canvas');
const ctx    = canvas.getContext('2d');
canvas.width  = window.innerWidth;
canvas.height = window.innerHeight - 100;

let racers = [];
let leaderboard = [];

let raceOver = false;
let raceResults = [];

// --- Race info overlay ---
let raceInfo = {
  name: '',
  track: '',
  trackStyle: '',
};

const ws = new WebSocket(`ws://${location.host}/race/ws`);
ws.onmessage = evt => {
  //console.log('raw JSON', evt.data);
  let data = JSON.parse(evt.data);
  if (Array.isArray(data)) {
    racers = data;
    leaderboard = racers.slice().sort((a,b)=>b.position-a.position).map((r,i)=>({...r, place:i+1}));
  } else {
    racers = data.racers || [];
    leaderboard = data.leaderboard || [];
    // --- Get race info from websocket payload if present ---
    if (data.raceInfo) {
      raceInfo = {
        name: data.raceInfo.name || '',
        track: data.raceInfo.track || '',
        trackStyle: data.raceInfo.trackStyle || '',
        trackLength: data.raceInfo.trackLength || 1000,
      };
      updateRaceInfo();
    }
  }

  drawFrame();
  // Check if race is over
  if (racers.length && racers.every(r => r.finished)) {
    if (!raceOver) {
      raceOver = true;
      // Sort by finishedTime ascending, assign place
      raceResults = racers.slice().sort((a,b)=>a.finishedTime-b.finishedTime).map((r,i)=>({
        ...r,
        place: i+1
      }));
      showStats();
    }
  } else {
    raceOver = false;
    raceResults = [];
    hideStats();
  }
};

function showStats() {
  let statsDiv = document.getElementById('race-stats');
  if (!statsDiv) {
    statsDiv = document.createElement('div');
    statsDiv.id = 'race-stats';
    statsDiv.style.position = 'fixed';
    statsDiv.style.top = '100px';
    statsDiv.style.right = '20px';
    statsDiv.style.background = 'rgba(0,0,0,0.85)';
    statsDiv.style.color = '#fff';
    statsDiv.style.padding = '20px 30px';
    statsDiv.style.borderRadius = '10px';
    statsDiv.style.zIndex = 1000;
    statsDiv.style.fontFamily = 'sans-serif';
    statsDiv.style.boxShadow = '0 2px 12px #0008';
    document.body.appendChild(statsDiv);
  }
  let html = `<h2 style='margin-top:0'>Race Results</h2><table style='color:#fff;min-width:200px'>`;
  html += `<tr><th>Place</th><th>Name</th><th>Time (s)</th></tr>`;
  raceResults.forEach(r => {
    html += `<tr><td>${r.place}</td><td style='color:${r.color}'>${r.name}</td><td>${r.finishedTime.toFixed(4)}</td></tr>`;
  });
  html += `</table>`;
  html += `<div style='text-align:center;margin-top:18px;'><button id='race-again-btn' style='font-size:1.1em;padding:8px 24px;background:#28a745;color:#fff;border:none;border-radius:6px;cursor:pointer;'>Run Race Again</button></div>`;

  // --- Race history summary section ---
  html += `<div id='race-history-summary' style='margin-top:30px;'><h3>Recent Race Summaries</h3><div id='race-history-content' style='min-height:40px;'>Loading...</div></div>`;

  // --- Racer stats section ---
  html += `<div id='racer-stats-summary' style='margin-top:30px;'><h3>Racer Podium Finishes</h3><div id='racer-stats-content' style='min-height:40px;'>Loading...</div></div>`;

  statsDiv.innerHTML = html;
  document.getElementById('race-again-btn').onclick = () => {
    ws.send(JSON.stringify({ action: 'restart' }));
    hideStats();
  };

  // Fetch and show race history summary (AJAX)
  fetch('/race-history')
    .then(r=>r.json())
    .then(data=>{
      let content = '';
      if (data && data.length) {
        content += `<table style='color:#fff;min-width:250px;font-size:0.95em;'>`;
        content += `<tr><th>Date</th><th>Name</th><th>Track</th><th>Style</th><th>Winner</th><th>Time (s)</th></tr>`;
        data.forEach(race => {
          content += `<tr><td>${race.date}</td><td>${race.name}</td><td>${race.track}</td><td>${race.trackStyle}</td><td>${race.winnerName}</td><td>${race.winnerTime.toFixed(4)}</td></tr>`;
        });
        content += `</table>`;
      } else {
        content = '<em>No race history yet.</em>';
      }
      document.getElementById('race-history-content').innerHTML = content;
    })
    .catch(()=>{
      document.getElementById('race-history-content').innerHTML = '<em>Could not load race history.</em>';
    });

  // Fetch and show racer podium stats (AJAX)
  fetch('/racer-podiums')
    .then(r=>r.json())
    .then(data=>{
      let content = '';
      if (data && data.length) {
        content += `<table style='color:#fff;min-width:250px;font-size:0.95em;'>`;
        content += `<tr><th>Racer</th><th>1st</th><th>2nd</th><th>3rd</th></tr>`;
        data.forEach(racer => {
          content += `<tr><td style='color:${racer.color}'>${racer.name}</td><td>${racer.first}</td><td>${racer.second}</td><td>${racer.third}</td></tr>`;
        });
        content += `</table>`;
      } else {
        content = '<em>No racer stats yet.</em>';
      }
      document.getElementById('racer-stats-content').innerHTML = content;
    })
    .catch(()=>{
      document.getElementById('racer-stats-content').innerHTML = '<em>Could not load racer stats.</em>';
    });
}

function hideStats() {
  let statsDiv = document.getElementById('race-stats');
  if (statsDiv) statsDiv.remove();
}

function drawFrame() {
  ctx.clearRect(0,0,canvas.width,canvas.height);

  // --- Track color based on style ---
  let trackColor = '#555'; // default
  switch (raceInfo.trackStyle.toLowerCase()) {
    case 'rubber': trackColor = '#333'; break;
    case 'gravel': trackColor = '#888'; break;
    case 'sand': trackColor = '#ffe082'; break;
    case 'snow': trackColor = '#b3e0ff'; break;
    case 'dirt': trackColor = '#b97a57'; break;
    case 'grass': trackColor = '#4caf50'; break;
    case 'stone': trackColor = '#8b4513'; break;
    case 'blacktop': trackColor = '#555'; break;
    case 'clay': trackColor = '#a0522d'; break;
    // add more styles as needed
    default: trackColor = '#555'; break;
  }

  // lanes
  canvas.style.background = trackColor;
  const trackYOffset = 250; // Further increased offset to lower the track
  racers.forEach((r,i)=>{
    const y = trackYOffset + i*50;
    ctx.strokeStyle = '#000';
    ctx.beginPath();
    ctx.moveTo(0,y);
    ctx.lineTo(canvas.width,y);
    ctx.stroke();
  });

  // start/finish lines
  const sx = 50, fx = canvas.width - 50;
  [sx,fx].forEach(x=>{
    ctx.strokeStyle='#fff';
    ctx.lineWidth=3;
    ctx.beginPath();
    ctx.moveTo(x,trackYOffset-20);
    ctx.lineTo(x,trackYOffset-20+(racers.length-1)*50+40);
    ctx.stroke();
  });

  // racers
  racers.forEach((r,i)=>{
    const y = trackYOffset + i*50;
    const x = (r.position/raceInfo.trackLength)*(canvas.width-100)+50;

    ctx.fillStyle = '#fff';
    ctx.font = '14px sans-serif';
    ctx.textAlign = 'center'; ctx.textBaseline = 'bottom';
    ctx.fillText(r.name, x, y - 15);

    ctx.fillStyle = r.color;
    ctx.beginPath();
    ctx.arc(x,y,10,0,2*Math.PI);
    ctx.fill();
    ctx.strokeStyle = 'black'; // Set the outline color
    ctx.lineWidth = 2; // Set the outline thickness
    ctx.stroke(); // Draw the outline
  });

  // Draw leaderboard (centered above track)
  if (leaderboard && leaderboard.length && !raceOver) {
    ctx.save();
    ctx.globalAlpha = 0.92;
    // Calculate leaderboard box position
    const boxWidth = 320;
    const boxHeight = 30 + leaderboard.length * 28;
    const boxX = (canvas.width - boxWidth) / 2;
    const boxY = 40; // above track
    ctx.fillStyle = '#222';
    ctx.fillRect(boxX, boxY, boxWidth, boxHeight);
    ctx.globalAlpha = 1;
    ctx.font = 'bold 16px sans-serif';
    ctx.fillStyle = '#fff';
    ctx.textAlign = 'center';
    ctx.fillText('Leaderboard', boxX + boxWidth/2, boxY + 22);
    ctx.font = '14px sans-serif';
    const leaderPos = leaderboard[0].position;
    const leaderSpeed = leaderboard[0].speed;
    leaderboard.forEach((r,i)=>{
      ctx.fillStyle = r.color;
      let behind = '';
      if (i > 0) {
        const dist = leaderPos - r.position;
        let t = leaderSpeed > 0 ? dist / leaderSpeed : 0;
        if (t < 0) t = 0;
        behind = `  (+${t.toFixed(4)}s)`;
      }
      ctx.textAlign = 'left';
      ctx.fillText(`${i+1}. ${r.name}${behind}`, boxX + 20, boxY + 50 + i*24);
    });
    ctx.restore();
  }
}

function updateRaceInfo() {
  const infoDiv = document.getElementById('race-info');
  if (!infoDiv) return;
  let html = '';
  if (raceInfo.name) html += `<div><strong>Race:</strong> ${raceInfo.name}</div>`;
  if (raceInfo.track) html += `<div><strong>Track:</strong> ${raceInfo.track}</div>`;
  if (raceInfo.trackStyle) html += `<div><strong>Style:</strong> ${raceInfo.trackStyle}</div>`;
  infoDiv.innerHTML = html;
}
