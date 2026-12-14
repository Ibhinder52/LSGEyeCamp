document.addEventListener('DOMContentLoaded', () => {
  const form = document.getElementById('eyeCampForm');
  const btnSave = document.getElementById('btnSave');
  const btnReset = document.getElementById('btnReset');
  const txtITSNo = document.getElementById('txtITSNo');
  const txtAge = document.getElementById('txtAge');
  const txtRemarks = document.getElementById('txtRemarks');
  const remarksGroup = document.getElementById('remarksGroup');
  const remarksReqStar = document.getElementById('remarksReqStar');
  const alertBanner = document.getElementById('alertBanner');
  const toastNotification = document.getElementById('toastNotification');
  const statTotal = document.getElementById('statTotal');
  const statFirstTime = document.getElementById('statFirstTime');
  const statGlasses = document.getElementById('statGlasses');
  const statCataractsDetected = document.getElementById('statCataractsDetected');

  // Vision Test inputs
  const txtDistanceVisionLeft = document.getElementById('txtDistanceVisionLeft');
  const txtDistanceVisionRight = document.getElementById('txtDistanceVisionRight');
  const txtNearVisionLeft = document.getElementById('txtNearVisionLeft');
  const txtNearVisionRight = document.getElementById('txtNearVisionRight');
  const txtColorBlindnessLeft = document.getElementById('txtColorBlindnessLeft');
  const txtColorBlindnessRight = document.getElementById('txtColorBlindnessRight');
  const btnQuickNormal = document.getElementById('btnQuickNormal');

  // Embedded Spectacle Prescription inputs
  const txtRightEyeSph = document.getElementById('txtRightEyeSph');
  const txtRightEyeCyl = document.getElementById('txtRightEyeCyl');
  const txtRightEyeAxis = document.getElementById('txtRightEyeAxis');
  const txtRightEyeAdd = document.getElementById('txtRightEyeAdd');
  const txtRightEyeVa = document.getElementById('txtRightEyeVa');
  const txtLeftEyeSph = document.getElementById('txtLeftEyeSph');
  const txtLeftEyeCyl = document.getElementById('txtLeftEyeCyl');
  const txtLeftEyeAxis = document.getElementById('txtLeftEyeAxis');
  const txtLeftEyeAdd = document.getElementById('txtLeftEyeAdd');
  const txtLeftEyeVa = document.getElementById('txtLeftEyeVa');

  // Spectacle Prescription Modal elements
  const prescriptionModal = document.getElementById('prescriptionModal');
  const btnOpenPrescription = document.getElementById('btnOpenPrescription');
  const btnClosePrescription = document.getElementById('btnClosePrescription');
  const btnPrintPrescription = document.getElementById('btnPrintPrescription');
  const rxPatientName = document.getElementById('rxPatientName');
  const rxAgeSex = document.getElementById('rxAgeSex');
  const rxDate = document.getElementById('rxDate');
  const rxNumber = document.getElementById('rxNumber');
  const rxRemarks = document.getElementById('rxRemarks');
  const rxRightSph = document.getElementById('rxRightSph');
  const rxRightCyl = document.getElementById('rxRightCyl');
  const rxRightAxis = document.getElementById('rxRightAxis');
  const rxRightAdd = document.getElementById('rxRightAdd');
  const rxRightVa = document.getElementById('rxRightVa');
  const rxLeftSph = document.getElementById('rxLeftSph');
  const rxLeftCyl = document.getElementById('rxLeftCyl');
  const rxLeftAxis = document.getElementById('rxLeftAxis');
  const rxLeftAdd = document.getElementById('rxLeftAdd');
  const rxLeftVa = document.getElementById('rxLeftVa');

  // Glaucoma (IOP) inputs
  const txtRightEyeIop = document.getElementById('txtRightEyeIop');
  const txtLeftEyeIop = document.getElementById('txtLeftEyeIop');
  const statusRightEyeIop = document.getElementById('statusRightEyeIop');
  const statusLeftEyeIop = document.getElementById('statusLeftEyeIop');

  let isSubmitting = false;

  // Summary strip: hidden by default, shown on click
  const btnToggleSummary = document.getElementById('btnToggleSummary');
  const statsStrip = document.getElementById('statsStrip');
  if (btnToggleSummary && statsStrip) {
    btnToggleSummary.addEventListener('click', () => {
      const show = statsStrip.hasAttribute('hidden');
      statsStrip.toggleAttribute('hidden', !show);
      btnToggleSummary.setAttribute('aria-expanded', String(show));
      document.getElementById('toggleSummaryText').textContent = show ? 'Hide Summary' : 'Show Summary';
      if (show) loadTodayStats();
    });
  }

  // Today's list modal (opened from the Glaucoma summary card)
  const glaucomaCard = document.getElementById('glaucomaCard');
  const todayModal = document.getElementById('todayModal');
  const todayRows = document.getElementById('todayRows');
  const todayEmpty = document.getElementById('todayEmpty');
  const todayCount = document.getElementById('todayCount');
  let todayData = [];
  let todayFilter = 'All';

  // Overall category per person: worst eye wins (High > Low > Normal > None)
  function rowCategory(r) {
    const s = [r.rightEyeGlaucomaStatus, r.leftEyeGlaucomaStatus];
    if (s.some(x => x && x.startsWith('High'))) return 'High';
    if (s.includes('Low')) return 'Low';
    if (s.includes('Normal')) return 'Normal';
    return 'None';
  }

  function iopCell(iop, status) {
    if (iop === null || iop === undefined) return '<span class="glc-status glc-none">—</span>';
    const css = status === 'Low' ? 'glc-low' : status === 'Normal' ? 'glc-normal' : 'glc-high';
    return `<div class="today-iop"><span class="today-iop-val">${iop} mmHg</span><span class="glc-status ${css}">${escapeHtml(status || '')}</span></div>`;
  }

  function renderTodayRows() {
    const rows = todayFilter === 'All' ? todayData : todayData.filter(r => rowCategory(r) === todayFilter);
    todayCount.textContent = rows.length;
    todayRows.innerHTML = rows.map((r, i) => {
      const t = new Date(r.createdDate);
      const time = t.toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' });
      return `<tr>
        <td>${i + 1}</td>
        <td><strong>${escapeHtml(r.itsNo)}</strong></td>
        <td>${r.age} / ${escapeHtml(r.gender)}</td>
        <td>${iopCell(r.rightEyeIop, r.rightEyeGlaucomaStatus)}</td>
        <td>${iopCell(r.leftEyeIop, r.leftEyeGlaucomaStatus)}</td>
        <td>${time}</td>
      </tr>`;
    }).join('');
    todayEmpty.style.display = rows.length ? 'none' : 'block';
    document.querySelectorAll('.today-filter').forEach(b =>
      b.classList.toggle('active', b.dataset.filter === todayFilter));
  }

  async function openTodayModal(filter) {
    todayFilter = filter || 'All';
    todayRows.innerHTML = '';
    todayEmpty.style.display = 'none';
    todayModal.classList.add('show');
    todayModal.setAttribute('aria-hidden', 'false');
    try {
      const res = await fetch('/api/eyecamp/today');
      const json = await res.json();
      if (!res.ok || !json.success) throw new Error(json.message || 'Request failed');
      todayData = json.data || [];
      renderTodayRows();
    } catch (err) {
      todayEmpty.textContent = `Could not load today's list: ${err.message}`;
      todayEmpty.style.display = 'block';
    }
  }

  function closeTodayModal() {
    todayModal.classList.remove('show');
    todayModal.setAttribute('aria-hidden', 'true');
  }

  if (glaucomaCard && todayModal) {
    glaucomaCard.addEventListener('click', (e) => {
      const chip = e.target.closest('.glc-chip');
      openTodayModal(chip ? chip.dataset.filter : 'All');
    });
    glaucomaCard.addEventListener('keydown', (e) => {
      if (e.key === 'Enter' || e.key === ' ') {
        e.preventDefault();
        openTodayModal('All');
      }
    });
    document.getElementById('btnCloseToday').addEventListener('click', closeTodayModal);
    todayModal.addEventListener('click', (e) => { if (e.target === todayModal) closeTodayModal(); });
    document.querySelectorAll('.today-filter').forEach(b =>
      b.addEventListener('click', () => { todayFilter = b.dataset.filter; renderTodayRows(); }));
    document.addEventListener('keydown', (e) => {
      if (e.key === 'Escape' && todayModal.classList.contains('show')) closeTodayModal();
    });
  }

  // Low: < 10, Normal: 10-24, High risk: > 24
  function getGlaucomaStatus(raw) {
    const text = (raw ?? '').toString().trim();
    if (text === '') return null;
    const v = Number(text);
    if (!Number.isFinite(v) || v < 0 || v > 100) return { label: 'Invalid (0 - 100)', css: 'glc-high' };
    if (v < 10) return { label: 'Low', css: 'glc-low' };
    if (v <= 24) return { label: 'Normal', css: 'glc-normal' };
    return { label: 'High Risk of Glaucoma', css: 'glc-high' };
  }

  function updateGlaucomaStatus(input, badge) {
    if (!input || !badge) return;
    const s = getGlaucomaStatus(input.value);
    badge.className = 'glc-status ' + (s ? s.css : 'glc-none');
    badge.textContent = s ? s.label : '—';
  }

  [[txtRightEyeIop, statusRightEyeIop], [txtLeftEyeIop, statusLeftEyeIop]].forEach(([input, badge]) => {
    if (input) input.addEventListener('input', () => updateGlaucomaStatus(input, badge));
  });

  // Open Prescription Modal & Pre-populate
  function openPrescriptionModal() {
    if (!prescriptionModal) return;

    const itsVal = txtITSNo.value.trim();
    const ageVal = txtAge.value.trim();
    const genderVal = document.querySelector('input[name="Gender"]:checked')?.value || '';

    if (rxPatientName) rxPatientName.value = itsVal ? `ITS: ${itsVal}` : '';
    if (rxAgeSex) rxAgeSex.value = (ageVal ? `${ageVal} Yrs` : '') + (genderVal ? ` / ${genderVal}` : '');
    
    const today = new Date();
    const day = String(today.getDate()).padStart(2, '0');
    const month = String(today.getMonth() + 1).padStart(2, '0');
    const year = today.getFullYear();
    if (rxDate) rxDate.value = `${day}/${month}/${year}`;

    if (rxNumber) rxNumber.value = itsVal ? `RX-${itsVal}` : `RX-${Math.floor(1000 + Math.random() * 9000)}`;
    if (rxRemarks) rxRemarks.value = txtRemarks.value.trim();

    if (rxRightSph) rxRightSph.value = txtRightEyeSph ? txtRightEyeSph.value.trim() : '';
    if (rxRightCyl) rxRightCyl.value = txtRightEyeCyl ? txtRightEyeCyl.value.trim() : '';
    if (rxRightAxis) rxRightAxis.value = txtRightEyeAxis ? txtRightEyeAxis.value.trim() : '';
    if (rxRightAdd) rxRightAdd.value = txtRightEyeAdd ? txtRightEyeAdd.value.trim() : '';
    if (rxRightVa) {
      rxRightVa.value = (txtRightEyeVa && txtRightEyeVa.value.trim()) 
        ? txtRightEyeVa.value.trim() 
        : (txtDistanceVisionRight ? txtDistanceVisionRight.value.trim() : '');
    }

    if (rxLeftSph) rxLeftSph.value = txtLeftEyeSph ? txtLeftEyeSph.value.trim() : '';
    if (rxLeftCyl) rxLeftCyl.value = txtLeftEyeCyl ? txtLeftEyeCyl.value.trim() : '';
    if (rxLeftAxis) rxLeftAxis.value = txtLeftEyeAxis ? txtLeftEyeAxis.value.trim() : '';
    if (rxLeftAdd) rxLeftAdd.value = txtLeftEyeAdd ? txtLeftEyeAdd.value.trim() : '';
    if (rxLeftVa) {
      rxLeftVa.value = (txtLeftEyeVa && txtLeftEyeVa.value.trim()) 
        ? txtLeftEyeVa.value.trim() 
        : (txtDistanceVisionLeft ? txtDistanceVisionLeft.value.trim() : '');
    }

    prescriptionModal.classList.add('show');
    prescriptionModal.setAttribute('aria-hidden', 'false');
  }

  function closePrescriptionModal() {
    if (!prescriptionModal) return;
    prescriptionModal.classList.remove('show');
    prescriptionModal.setAttribute('aria-hidden', 'true');
  }

  if (btnOpenPrescription) {
    btnOpenPrescription.addEventListener('click', openPrescriptionModal);
  }

  if (btnClosePrescription) {
    btnClosePrescription.addEventListener('click', closePrescriptionModal);
  }

  if (btnPrintPrescription) {
    btnPrintPrescription.addEventListener('click', () => {
      window.print();
    });
  }

  if (prescriptionModal) {
    prescriptionModal.addEventListener('click', (e) => {
      if (e.target === prescriptionModal) {
        closePrescriptionModal();
      }
    });
  }

  document.addEventListener('keydown', (e) => {
    if (e.key === 'Escape' && prescriptionModal && prescriptionModal.classList.contains('show')) {
      closePrescriptionModal();
    }
  });

  // Quick fill button for normal vision
  if (btnQuickNormal) {
    btnQuickNormal.addEventListener('click', () => {
      if (txtDistanceVisionLeft) txtDistanceVisionLeft.value = '6/6';
      if (txtDistanceVisionRight) txtDistanceVisionRight.value = '6/6';
      if (txtNearVisionLeft) txtNearVisionLeft.value = 'N6';
      if (txtNearVisionRight) txtNearVisionRight.value = 'N6';
      if (txtColorBlindnessLeft) txtColorBlindnessLeft.value = 'Normal';
      if (txtColorBlindnessRight) txtColorBlindnessRight.value = 'Normal';
    });
  }

  // Set initial focus to ITSNo for immediate entry
  txtITSNo.focus();

  // Load initial statistics
  loadTodayStats();

  // Conditional Remarks Visibility when FirstTimeDetection changes
  const firstTimeRadios = document.querySelectorAll('input[name="FirstTimeDetection"]');
  firstTimeRadios.forEach(radio => {
    radio.addEventListener('change', handleFirstTimeChange);
  });

  function handleFirstTimeChange() {
    const isFirstTime = document.querySelector('input[name="FirstTimeDetection"]:checked')?.value === 'true';
    if (isFirstTime) {
      remarksGroup.classList.add('show');
      remarksReqStar.style.display = 'inline';
      txtRemarks.setAttribute('required', 'required');
      setTimeout(() => txtRemarks.focus(), 150);
    } else {
      remarksGroup.classList.remove('show');
      remarksReqStar.style.display = 'none';
      txtRemarks.removeAttribute('required');
      txtRemarks.value = '';
    }
  }

  // Keyboard shortcut: Ctrl + Enter to submit form
  form.addEventListener('keydown', (e) => {
    if (e.ctrlKey && e.key === 'Enter') {
      e.preventDefault();
      if (!isSubmitting) {
        form.requestSubmit();
      }
    }
  });

  // Numeric sanitization for ITSNo (digits only, max 8)
  txtITSNo.addEventListener('input', (e) => {
    e.target.value = e.target.value.replace(/\D/g, '').slice(0, 8);
  });

  // Reset form handler
  btnReset.addEventListener('click', () => {
    resetForm();
  });

  function resetForm() {
    form.reset();
    document.getElementById('genderMale').checked = true;
    document.getElementById('glassesNo').checked = true;
    const cataractsNo = document.getElementById('cataractsNo');
    if (cataractsNo) cataractsNo.checked = true;
    document.getElementById('firstTimeNo').checked = true;

    if (txtDistanceVisionLeft) txtDistanceVisionLeft.value = '';
    if (txtDistanceVisionRight) txtDistanceVisionRight.value = '';
    if (txtNearVisionLeft) txtNearVisionLeft.value = '';
    if (txtNearVisionRight) txtNearVisionRight.value = '';
    if (txtColorBlindnessLeft) txtColorBlindnessLeft.value = '';
    if (txtColorBlindnessRight) txtColorBlindnessRight.value = '';

    if (txtRightEyeSph) txtRightEyeSph.value = '';
    if (txtRightEyeCyl) txtRightEyeCyl.value = '';
    if (txtRightEyeAxis) txtRightEyeAxis.value = '';
    if (txtRightEyeAdd) txtRightEyeAdd.value = '';
    if (txtRightEyeVa) txtRightEyeVa.value = '';
    if (txtLeftEyeSph) txtLeftEyeSph.value = '';
    if (txtLeftEyeCyl) txtLeftEyeCyl.value = '';
    if (txtLeftEyeAxis) txtLeftEyeAxis.value = '';
    if (txtLeftEyeAdd) txtLeftEyeAdd.value = '';
    if (txtLeftEyeVa) txtLeftEyeVa.value = '';

    if (txtRightEyeIop) txtRightEyeIop.value = '';
    if (txtLeftEyeIop) txtLeftEyeIop.value = '';
    updateGlaucomaStatus(txtRightEyeIop, statusRightEyeIop);
    updateGlaucomaStatus(txtLeftEyeIop, statusLeftEyeIop);

    remarksGroup.classList.remove('show');
    remarksReqStar.style.display = 'none';
    txtRemarks.removeAttribute('required');
    txtRemarks.value = '';
    clearAlert();
    txtITSNo.focus();
  }

  // Double-submit prevention & submission handler
  form.addEventListener('submit', async (e) => {
    e.preventDefault();

    if (isSubmitting) {
      console.warn('Submission already in progress. Ignoring duplicate click.');
      return;
    }

    clearAlert();

    const itsNo = txtITSNo.value.trim();
    const gender = document.querySelector('input[name="Gender"]:checked')?.value;
    const ageVal = parseInt(txtAge.value.trim(), 10);
    const currentlyWearingGlasses = document.querySelector('input[name="CurrentlyWearingGlasses"]:checked')?.value === 'true';
    const cataractsDetected = document.querySelector('input[name="CataractsDetected"]:checked')?.value === 'true';
    const firstTimeDetection = document.querySelector('input[name="FirstTimeDetection"]:checked')?.value === 'true';
    const remarks = txtRemarks.value.trim();

    // Client-side validations
    if (!itsNo || itsNo.length !== 8) {
      showAlert('Please enter a valid 8-digit ITS Number.', 'error');
      txtITSNo.focus();
      return;
    }

    if (!gender) {
      showAlert('Please select a Gender.', 'error');
      return;
    }

    if (isNaN(ageVal) || ageVal < 1 || ageVal > 120) {
      showAlert('Please enter a valid Age between 1 and 120.', 'error');
      txtAge.focus();
      return;
    }

    if (firstTimeDetection && !remarks) {
      showAlert('Remarks are required when First Time Detection is Yes.', 'error');
      txtRemarks.focus();
      return;
    }

    for (const [input, label] of [[txtRightEyeIop, 'Right eye'], [txtLeftEyeIop, 'Left eye']]) {
      if (input && input.value.trim() !== '') {
        const v = Number(input.value.trim());
        if (!Number.isFinite(v) || v < 0 || v > 100) {
          showAlert(`${label} IOP must be a number between 0 and 100 mmHg.`, 'error');
          input.focus();
          return;
        }
      }
    }

    // Set submitting state & disable button immediately to prevent double-click
    isSubmitting = true;
    setButtonLoading(true);

    const payload = {
      ITSNo: itsNo,
      Gender: gender,
      Age: ageVal,
      CurrentlyWearingGlasses: currentlyWearingGlasses,
      CataractsDetected: cataractsDetected,
      FirstTimeDetection: firstTimeDetection,
      DistanceVisionLeft: txtDistanceVisionLeft ? txtDistanceVisionLeft.value.trim() || null : null,
      DistanceVisionRight: txtDistanceVisionRight ? txtDistanceVisionRight.value.trim() || null : null,
      NearVisionLeft: txtNearVisionLeft ? txtNearVisionLeft.value.trim() || null : null,
      NearVisionRight: txtNearVisionRight ? txtNearVisionRight.value.trim() || null : null,
      ColorBlindnessLeft: txtColorBlindnessLeft ? txtColorBlindnessLeft.value.trim() || null : null,
      ColorBlindnessRight: txtColorBlindnessRight ? txtColorBlindnessRight.value.trim() || null : null,
      RightEyeSph: txtRightEyeSph ? txtRightEyeSph.value.trim() || null : null,
      RightEyeCyl: txtRightEyeCyl ? txtRightEyeCyl.value.trim() || null : null,
      RightEyeAxis: txtRightEyeAxis ? txtRightEyeAxis.value.trim() || null : null,
      RightEyeAdd: txtRightEyeAdd ? txtRightEyeAdd.value.trim() || null : null,
      RightEyeVa: txtRightEyeVa ? txtRightEyeVa.value.trim() || null : null,
      LeftEyeSph: txtLeftEyeSph ? txtLeftEyeSph.value.trim() || null : null,
      LeftEyeCyl: txtLeftEyeCyl ? txtLeftEyeCyl.value.trim() || null : null,
      LeftEyeAxis: txtLeftEyeAxis ? txtLeftEyeAxis.value.trim() || null : null,
      LeftEyeAdd: txtLeftEyeAdd ? txtLeftEyeAdd.value.trim() || null : null,
      LeftEyeVa: txtLeftEyeVa ? txtLeftEyeVa.value.trim() || null : null,
      RightEyeIop: txtRightEyeIop && txtRightEyeIop.value.trim() !== '' ? Number(txtRightEyeIop.value.trim()) : null,
      LeftEyeIop: txtLeftEyeIop && txtLeftEyeIop.value.trim() !== '' ? Number(txtLeftEyeIop.value.trim()) : null,
      Remarks: remarks || null
    };

    try {
      const response = await fetch('/api/eyecamp/save', {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
          'Accept': 'application/json'
        },
        body: JSON.stringify(payload)
      });

      const result = await response.json();

      if (response.ok && result.success) {
        showToast(`Screening saved for ITS ${itsNo}! Record ID #${result.data?.id || ''}`);
        
        const savedIts = itsNo;
        const savedAge = ageVal;
        const savedGender = gender;
        const savedRemarks = remarks;
        const savedRtVa = txtDistanceVisionRight ? txtDistanceVisionRight.value.trim() : '';
        const savedLtVa = txtDistanceVisionLeft ? txtDistanceVisionLeft.value.trim() : '';

        const actionHtml = `
          <button type="button" id="btnBannerPrintRx" style="margin-left:auto; background:#006a38; color:#ffffff; border:none; border-radius:6px; padding:6px 14px; font-weight:700; cursor:pointer; font-size:0.85rem; display:inline-flex; align-items:center; gap:6px;">
            <span>📄 Print Rx Slip</span>
          </button>
        `;
        showAlert(`Entry saved successfully! (ID: #${result.data?.id || ''} for ITS: ${savedIts})`, 'success', actionHtml);

        const btnBannerPrintRx = document.getElementById('btnBannerPrintRx');
        if (btnBannerPrintRx) {
          btnBannerPrintRx.addEventListener('click', () => {
            if (rxPatientName) rxPatientName.value = `ITS: ${savedIts}`;
            if (rxAgeSex) rxAgeSex.value = `${savedAge} Yrs / ${savedGender}`;
            const today = new Date();
            const day = String(today.getDate()).padStart(2, '0');
            const month = String(today.getMonth() + 1).padStart(2, '0');
            if (rxDate) rxDate.value = `${day}/${month}/${today.getFullYear()}`;
            if (rxNumber) rxNumber.value = `RX-${result.data?.id || savedIts}`;
            if (rxRemarks) rxRemarks.value = savedRemarks || '';
            if (rxRightVa) rxRightVa.value = savedRtVa;
            if (rxLeftVa) rxLeftVa.value = savedLtVa;
            openPrescriptionModal();
          });
        }

        // Reset form to allow entering new form values immediately
        resetForm();

        // Refresh stats
        loadTodayStats();
      } else {
        const errorMsg = result.message || 'Error occurred while saving data.';
        showAlert(errorMsg, 'error');
      }
    } catch (err) {
      console.error('Save error:', err);
      showAlert(`Network or server error: ${err.message}`, 'error');
    } finally {
      // Re-enable button after response
      isSubmitting = false;
      setButtonLoading(false);
      txtITSNo.focus();
    }
  });

  function setButtonLoading(loading) {
    if (loading) {
      btnSave.disabled = true;
      btnSave.innerHTML = `
        <span class="spinner"></span>
        <span>Saving Entry...</span>
      `;
    } else {
      btnSave.disabled = false;
      btnSave.innerHTML = `
        <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.5" stroke-linecap="round" stroke-linejoin="round">
          <path d="M19 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h11l5 5v11a2 2 0 0 1-2 2z"></path>
          <polyline points="17 21 17 13 7 13 7 21"></polyline>
          <polyline points="7 3 7 8 15 8"></polyline>
        </svg>
        <span>Save Screening Entry</span>
      `;
    }
  }

  function showAlert(message, type, htmlAction = '') {
    alertBanner.innerHTML = `<span>${message}</span>${htmlAction}`;
    alertBanner.className = `alert-banner ${type}`;
    alertBanner.style.display = 'flex';
  }

  function clearAlert() {
    alertBanner.innerHTML = '';
    alertBanner.className = 'alert-banner';
    alertBanner.style.display = 'none';
  }

  function showToast(message) {
    const toastText = document.getElementById('toastText');
    if (toastText) toastText.textContent = message;
    toastNotification.classList.add('active');
    setTimeout(() => {
      toastNotification.classList.remove('active');
    }, 4000);
  }

  async function loadTodayStats() {
    try {
      const res = await fetch('/api/eyecamp/stats');
      if (res.ok) {
        const json = await res.json();
        if (json.success && json.data) {
          statTotal.textContent = json.data.totalToday;
          statFirstTime.textContent = json.data.firstTimeCount;
          statGlasses.textContent = json.data.glassesCount;
          const statGlaucomaHigh = document.getElementById('statGlaucomaHigh');
          const statGlaucomaLow = document.getElementById('statGlaucomaLow');
          const statGlaucomaNormal = document.getElementById('statGlaucomaNormal');
          if (statGlaucomaHigh) statGlaucomaHigh.textContent = json.data.glaucomaHighCount ?? 0;
          if (statGlaucomaLow) statGlaucomaLow.textContent = json.data.glaucomaLowCount ?? 0;
          if (statGlaucomaNormal) statGlaucomaNormal.textContent = json.data.glaucomaNormalCount ?? 0;
          if (statCataractsDetected) {
            statCataractsDetected.textContent = json.data.cataractsCount ?? 0;
          }
        }
      }
    } catch (e) {
      console.warn('Could not load stats:', e);
    }
  }

  function escapeHtml(str) {
    if (!str) return '';
    return str
      .replace(/&/g, '&amp;')
      .replace(/</g, '&lt;')
      .replace(/>/g, '&gt;')
      .replace(/"/g, '&quot;')
      .replace(/'/g, '&#039;');
  }
});
