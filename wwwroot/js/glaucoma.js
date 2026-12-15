document.addEventListener('DOMContentLoaded', () => {
  const form = document.getElementById('glaucomaForm');
  const txtITSNo = document.getElementById('txtITSNo');
  const txtAge = document.getElementById('txtAge');
  const genderMale = document.getElementById('genderMale');
  const genderFemale = document.getElementById('genderFemale');
  const txtRight = document.getElementById('txtRightIop');
  const txtLeft = document.getElementById('txtLeftIop');
  const liveRight = document.getElementById('liveRight');
  const liveLeft = document.getElementById('liveLeft');
  const btnSave = document.getElementById('btnSave');
  const btnReset = document.getElementById('btnReset');
  const alertBanner = document.getElementById('glcAlert');
  const resultBox = document.getElementById('glcResult');
  const resultTitle = document.getElementById('glcResultTitle');
  const resultDetail = document.getElementById('glcResultDetail');
  const dupWarn = document.getElementById('glcDupWarn');
  const toast = document.getElementById('toastNotification');

  let isSubmitting = false;

  // ---------- classification (mirrors the server) ----------
  // Low: < 10, Normal: 10-24, High risk: > 24
  function classify(raw) {
    const text = (raw ?? '').toString().trim();
    if (text === '') return null;
    const v = Number(text);
    if (!Number.isFinite(v) || v < 0 || v > 100) return { label: 'Invalid (0 - 100)', css: 'glc-high', key: 'Invalid' };
    if (v < 10) return { label: 'Low', css: 'glc-low', key: 'Low' };
    if (v <= 24) return { label: 'Normal', css: 'glc-normal', key: 'Normal' };
    return { label: 'High Risk of Glaucoma', css: 'glc-high', key: 'High' };
  }

  function updateLive(input, badge) {
    const s = classify(input.value);
    badge.className = 'glc-status ' + (s ? s.css : 'glc-none');
    badge.textContent = s ? s.label : '—';
  }

  txtRight.addEventListener('input', () => updateLive(txtRight, liveRight));
  txtLeft.addEventListener('input', () => updateLive(txtLeft, liveLeft));

  // ---------- fast keyboard flow ----------
  txtITSNo.addEventListener('input', () => {
    txtITSNo.value = txtITSNo.value.replace(/\D/g, '').slice(0, 8);
    hideResult();
    clearAlert();
    dupWarn.classList.remove('show');
    if (txtITSNo.value.length === 8) {
      checkDuplicate(txtITSNo.value);
      genderMale.focus();
    }
  });

  // Gender: press M / F (or use arrow keys); Enter / selection moves on to Age
  [genderMale, genderFemale].forEach((radio) => {
    radio.addEventListener('keydown', (e) => {
      const k = e.key.toLowerCase();
      if (k === 'm' || k === 'f') {
        e.preventDefault();
        (k === 'm' ? genderMale : genderFemale).checked = true;
        txtAge.focus();
        txtAge.select();
      } else if (e.key === 'Enter') {
        e.preventDefault();
        if (genderMale.checked || genderFemale.checked) { txtAge.focus(); txtAge.select(); }
      }
    });
    radio.addEventListener('click', () => { txtAge.focus(); txtAge.select(); });
  });

  function nextOnEnter(from, to) {
    from.addEventListener('keydown', (e) => {
      if (e.key === 'Enter') {
        e.preventDefault();
        to.focus();
        to.select();
      }
    });
  }
  nextOnEnter(txtITSNo, genderMale);
  nextOnEnter(txtAge, txtRight);
  nextOnEnter(txtRight, txtLeft);
  // Enter on Left Eye submits via the form's default behaviour.

  async function checkDuplicate(its) {
    try {
      const res = await fetch(`/api/glaucoma/exists/${encodeURIComponent(its)}`);
      const json = await res.json();
      if (json.success && json.data === true && txtITSNo.value === its) dupWarn.classList.add('show');
    } catch { /* non-critical */ }
  }

  // ---------- reset ----------
  function resetForm(keepResult) {
    form.reset();
    updateLive(txtRight, liveRight);
    updateLive(txtLeft, liveLeft);
    dupWarn.classList.remove('show');
    clearAlert();
    if (!keepResult) hideResult();
    txtITSNo.focus();
  }
  btnReset.addEventListener('click', () => resetForm(false));
  txtITSNo.focus();

  // ---------- submit ----------
  form.addEventListener('submit', async (e) => {
    e.preventDefault();
    if (isSubmitting) return;
    clearAlert();

    const its = txtITSNo.value.trim();
    const rightRaw = txtRight.value.trim();
    const leftRaw = txtLeft.value.trim();
    const gender = genderMale.checked ? 'Male' : genderFemale.checked ? 'Female' : '';
    const age = parseInt(txtAge.value.trim(), 10);

    if (!/^\d{8}$/.test(its)) { showAlert('Please enter a valid 8-digit ITS Number.'); txtITSNo.focus(); return; }
    if (!gender) { showAlert('Please select Male or Female.'); genderMale.focus(); return; }
    if (isNaN(age) || age < 1 || age > 120) { showAlert('Please enter a valid Age between 1 and 120.'); txtAge.focus(); return; }
    if (rightRaw === '' && leftRaw === '') { showAlert('Enter the IOP for at least one eye.'); txtRight.focus(); return; }
    for (const [raw, input, name] of [[rightRaw, txtRight, 'Right eye'], [leftRaw, txtLeft, 'Left eye']]) {
      if (raw !== '') {
        const v = Number(raw);
        if (!Number.isFinite(v) || v < 0 || v > 100) {
          showAlert(`${name} IOP must be a number between 0 and 100 mmHg.`);
          input.focus();
          return;
        }
      }
    }

    isSubmitting = true;
    btnSave.disabled = true;
    btnSave.innerHTML = '<span class="spinner"></span><span>Saving...</span>';

    const payload = {
      ITSNo: its,
      Gender: gender,
      Age: age,
      RightEyeIop: rightRaw === '' ? null : Number(rightRaw),
      LeftEyeIop: leftRaw === '' ? null : Number(leftRaw)
    };

    // 1) Keep a copy on this device BEFORE sending, so nothing is lost if the save fails.
    const item = { id: `${Date.now()}-${Math.random().toString(36).slice(2, 8)}`, payload, at: new Date().toISOString(), error: '' };
    const queue = loadQueue();
    queue.push(item);
    saveQueue(queue);

    try {
      const out = await sendItem(item);
      if (out.ok) {
        removeFromQueue(item.id);
        showResult(its, payload, out.data);
        showToast(`Saved ITS ${its}`);
        resetForm(true);
        refreshIfVisible();
      } else if (out.rejected) {
        // Server says the data itself is invalid: retrying will never work, so don't keep it queued.
        removeFromQueue(item.id);
        showAlert(out.message);
      } else {
        // Server/network problem: data stays safe on this device and is retried automatically.
        markFailed(item.id, out.message);
        resetForm(true);               // clears the form (and any old alert) first...
        showFailure(its, out.message); // ...then show the failure so it is not wiped
      }
    } finally {
      isSubmitting = false;
      btnSave.disabled = false;
      btnSave.innerHTML = '<span>Save Test</span>';
      txtITSNo.focus();
      renderPending();
    }
  });

  // ---------- safety net: unsaved records are kept on this device and retried ----------
  const QUEUE_KEY = 'glaucomaPending';
  const pendingBar = document.getElementById('glcPending');
  const pendingText = document.getElementById('glcPendingText');
  const pendingList = document.getElementById('glcPendingList');
  const btnRetry = document.getElementById('btnRetryPending');
  let retrying = false;

  function loadQueue() {
    try { return JSON.parse(localStorage.getItem(QUEUE_KEY) || '[]'); } catch { return []; }
  }
  function saveQueue(q) {
    try { localStorage.setItem(QUEUE_KEY, JSON.stringify(q)); } catch { /* storage full/blocked */ }
  }
  function removeFromQueue(id) { saveQueue(loadQueue().filter(x => x.id !== id)); }
  function markFailed(id, message) {
    saveQueue(loadQueue().map(x => x.id === id ? { ...x, error: message } : x));
  }

  // Returns { ok, data } | { rejected, message } | { message } (retryable failure)
  async function sendItem(item) {
    try {
      const res = await fetch('/api/glaucoma/save', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json', 'Accept': 'application/json' },
        body: JSON.stringify(item.payload)
      });
      let json = null;
      try { json = await res.json(); } catch { /* non-JSON error page */ }
      if (res.ok && json && json.success) return { ok: true, data: json.data };
      const message = (json && json.message) || `Server error (${res.status})`;
      if (res.status >= 400 && res.status < 500) return { rejected: true, message };
      return { message };
    } catch (err) {
      return { message: `Cannot reach the server (${err.message})` };
    }
  }

  function beep() {
    try {
      const ctx = new (window.AudioContext || window.webkitAudioContext)();
      const o = ctx.createOscillator();
      const g = ctx.createGain();
      o.type = 'square'; o.frequency.value = 520; g.gain.value = 0.15;
      o.connect(g); g.connect(ctx.destination);
      o.start(); o.stop(ctx.currentTime + 0.5);
    } catch { /* audio not available */ }
  }

  function showFailure(its, message) {
    beep();
    alertBanner.innerHTML = '';
    const strong = document.createElement('strong');
    strong.textContent = `✖ NOT SAVED – ITS ${its}. `;
    const rest = document.createElement('span');
    rest.textContent = `${message}. The record is kept on this device and will be retried automatically – do not re-enter it.`;
    alertBanner.append(strong, rest);
    alertBanner.className = 'alert-banner error';
    alertBanner.style.display = 'flex';
    window.scrollTo({ top: 0, behavior: 'smooth' });
  }

  function renderPending() {
    const q = loadQueue();
    if (q.length === 0) { pendingBar.hidden = true; return; }
    pendingBar.hidden = false;
    pendingText.textContent = `${q.length} record${q.length > 1 ? 's' : ''} NOT saved to the server yet – kept safely on this device`;
    pendingList.textContent = q.map(x => `ITS ${x.payload.ITSNo}`).join(', ') + (q[0].error ? `  •  ${q[0].error}` : '');
  }

  async function retryPending() {
    if (retrying || isSubmitting) return;
    const q = loadQueue();
    if (q.length === 0) return;
    retrying = true;
    btnRetry.disabled = true;
    let saved = 0;
    for (const item of q) {
      const out = await sendItem(item);
      if (out.ok) { removeFromQueue(item.id); saved++; }
      else if (out.rejected) { removeFromQueue(item.id); }   // permanently invalid, drop it
      else { markFailed(item.id, out.message); break; }       // server still down: try again later
    }
    retrying = false;
    btnRetry.disabled = false;
    renderPending();
    if (saved > 0) { showToast(`${saved} pending record${saved > 1 ? 's' : ''} saved`); refreshIfVisible(); }
  }

  btnRetry.addEventListener('click', retryPending);
  window.addEventListener('online', retryPending);
  setInterval(retryPending, 15000);
  window.addEventListener('beforeunload', (e) => {
    if (loadQueue().length > 0) { e.preventDefault(); e.returnValue = ''; }
  });
  renderPending();
  retryPending();

  // ---------- result banner (big, so the operator can tell the person immediately) ----------
  function showResult(its, payload, data) {
    const overall = data?.overall;
    const cls = overall === 'Low' ? 'res-low' : overall === 'Normal' ? 'res-normal' : 'res-high';
    const title = overall === 'High Risk of Glaucoma' ? '⚠ HIGH RISK of Glaucoma'
      : overall === 'Low' ? 'Lower than normal pressure'
      : 'Normal pressure';
    const part = (label, iop, status) => iop === null ? `${label}: not tested` : `${label}: ${iop} mmHg (${status})`;
    resultBox.className = `glc-result show ${cls}`;
    resultTitle.textContent = `ITS ${its} (${payload.Age} / ${payload.Gender}) – ${title}`;
    resultDetail.textContent =
      `${part('Right', payload.RightEyeIop, data?.rightEyeStatus)}   |   ${part('Left', payload.LeftEyeIop, data?.leftEyeStatus)}`;
  }

  function hideResult() { resultBox.className = 'glc-result'; }

  function showAlert(message) {
    alertBanner.textContent = message;
    alertBanner.className = 'alert-banner error';
    alertBanner.style.display = 'flex';
  }
  function clearAlert() {
    alertBanner.textContent = '';
    alertBanner.className = 'alert-banner';
    alertBanner.style.display = 'none';
  }
  function showToast(message) {
    const t = document.getElementById('toastText');
    if (t) t.textContent = message;
    toast.classList.add('active');
    setTimeout(() => toast.classList.remove('active'), 2500);
  }

  // ---------- summary strip + today's list ----------
  const btnToggleSummary = document.getElementById('btnToggleSummary');
  const statsStrip = document.getElementById('statsStrip');
  const todayModal = document.getElementById('todayModal');
  const todayRows = document.getElementById('todayRows');
  const todayEmpty = document.getElementById('todayEmpty');
  const todayCount = document.getElementById('todayCount');
  let todayData = [];
  let todayFilter = 'All';

  function overallOf(r) {
    const s = [r.rightEyeStatus, r.leftEyeStatus];
    if (s.some(x => x && x.startsWith('High'))) return 'High';
    if (s.includes('Low')) return 'Low';
    if (s.includes('Normal')) return 'Normal';
    return 'None';
  }

  async function loadToday() {
    const res = await fetch('/api/glaucoma/today');
    const json = await res.json();
    if (!res.ok || !json.success) throw new Error(json.message || 'Request failed');
    todayData = json.data.rows || [];
    const s = json.data.stats || {};
    document.getElementById('statTotal').textContent = s.total ?? 0;
    document.getElementById('statLow').textContent = s.low ?? 0;
    document.getElementById('statNormal').textContent = s.normal ?? 0;
    document.getElementById('statHigh').textContent = s.high ?? 0;
  }

  function refreshIfVisible() {
    if (!statsStrip.hasAttribute('hidden') || todayModal.classList.contains('show')) {
      loadToday().then(() => { if (todayModal.classList.contains('show')) renderRows(); }).catch(() => {});
    }
  }

  btnToggleSummary.addEventListener('click', async () => {
    const show = statsStrip.hasAttribute('hidden');
    statsStrip.toggleAttribute('hidden', !show);
    btnToggleSummary.setAttribute('aria-expanded', String(show));
    document.getElementById('toggleSummaryText').textContent = show ? 'Hide Summary' : 'Show Summary';
    if (show) { try { await loadToday(); } catch (e) { console.warn(e); } }
  });

  function cell(iop, status) {
    if (iop === null || iop === undefined) return '<span class="glc-status glc-none">—</span>';
    const css = status === 'Low' ? 'glc-low' : status === 'Normal' ? 'glc-normal' : 'glc-high';
    return `<div class="today-iop"><span class="today-iop-val">${iop} mmHg</span><span class="glc-status ${css}">${escapeHtml(status || '')}</span></div>`;
  }

  function renderRows() {
    const rows = todayFilter === 'All' ? todayData : todayData.filter(r => overallOf(r) === todayFilter);
    todayCount.textContent = rows.length;
    todayRows.innerHTML = rows.map((r, i) => {
      const time = new Date(r.createdDate).toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' });
      return `<tr><td>${rows.length - i}</td><td><strong>${escapeHtml(r.itsNo)}</strong></td>
        <td>${r.age ?? '—'} / ${escapeHtml(r.gender || '—')}</td>
        <td>${cell(r.rightEyeIop, r.rightEyeStatus)}</td><td>${cell(r.leftEyeIop, r.leftEyeStatus)}</td><td>${time}</td></tr>`;
    }).join('');
    todayEmpty.style.display = rows.length ? 'none' : 'block';
    todayEmpty.textContent = 'No tests found.';
    document.querySelectorAll('.today-filter').forEach(b => b.classList.toggle('active', b.dataset.filter === todayFilter));
  }

  async function openToday(filter) {
    todayFilter = filter || 'All';
    todayRows.innerHTML = '';
    todayModal.classList.add('show');
    todayModal.setAttribute('aria-hidden', 'false');
    try {
      await loadToday();
      renderRows();
    } catch (err) {
      todayEmpty.textContent = `Could not load today's list: ${err.message}`;
      todayEmpty.style.display = 'block';
    }
  }

  function closeToday() {
    todayModal.classList.remove('show');
    todayModal.setAttribute('aria-hidden', 'true');
    txtITSNo.focus();
  }

  const card = document.getElementById('glaucomaCard');
  card.addEventListener('click', (e) => {
    const chip = e.target.closest('.glc-chip');
    openToday(chip ? chip.dataset.filter : 'All');
  });
  card.addEventListener('keydown', (e) => {
    if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); openToday('All'); }
  });
  document.getElementById('btnCloseToday').addEventListener('click', closeToday);
  todayModal.addEventListener('click', (e) => { if (e.target === todayModal) closeToday(); });
  document.querySelectorAll('.today-filter').forEach(b =>
    b.addEventListener('click', () => { todayFilter = b.dataset.filter; renderRows(); }));
  document.addEventListener('keydown', (e) => {
    if (e.key === 'Escape' && todayModal.classList.contains('show')) closeToday();
  });

  function escapeHtml(str) {
    if (!str) return '';
    return String(str).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;')
      .replace(/"/g, '&quot;').replace(/'/g, '&#039;');
  }
});
