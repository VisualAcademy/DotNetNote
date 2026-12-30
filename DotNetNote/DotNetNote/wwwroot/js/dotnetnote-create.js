$(function () {
    const form = document.getElementById('noteCreateForm');
    const content = form.elements.Content;
    const file = document.getElementById('create-file');
    const filename = document.getElementById('create-filename');
    const clearFile = document.getElementById('clear-file');
    const submit = form.querySelector('[type="submit"]');
    const reminder = $('#autosaveReminderModal');
    const minute = 60000;
    let warningTimer;
    let registrationTimer;

    function updateFields() {
        document.getElementById('create-length').textContent =
            Array.from(content.value).length.toLocaleString('ko-KR') + '자';
        filename.textContent = file.files[0]?.name ?? '선택한 파일 없음';
        clearFile.hidden = !file.files.length;
    }

    function stopTimers() {
        clearTimeout(warningTimer);
        clearTimeout(registrationTimer);
    }

    function scheduleRegistration() {
        stopTimers();
        warningTimer = setTimeout(() => reminder.modal('show'), 7 * minute);
        registrationTimer = setTimeout(register, 10 * minute);
    }

    function register() {
        stopTimers();
        // 모달의 포커스 제한을 해제한 후 첫 번째 오류 항목으로 이동합니다.
        if (reminder.hasClass('show')) {
            reminder.one('hidden.bs.modal', () => form.requestSubmit()).modal('hide');
        } else {
            form.requestSubmit();
        }
    }

    document.getElementById('create-timing').hidden = false;
    file.classList.add('sr-only');
    form.querySelector('.create-picker').hidden = false;
    filename.hidden = false;
    content.addEventListener('input', updateFields);
    file.addEventListener('change', updateFields);
    clearFile.addEventListener('click', () => {
        file.value = '';
        file.dispatchEvent(new Event('change', { bubbles: true }));
        file.focus();
    });

    form.addEventListener('input', scheduleRegistration);
    form.addEventListener('change', scheduleRegistration);
    $('#btnRemindLater').on('click', scheduleRegistration);
    $('#btnReminderSaveNow').on('click', register);

    // 브라우저와 jQuery 유효성 검사를 통과한 제출만 잠급니다.
    form.addEventListener('submit', event => {
        if (event.defaultPrevented) return;
        if (submit.disabled) {
            event.preventDefault();
            return;
        }
        stopTimers();
        submit.disabled = true;
        submit.textContent = '등록 중…';
    });

    window.addEventListener('pageshow', () => {
        submit.disabled = false;
        submit.textContent = '글 등록';
        updateFields();
    });
    updateFields();
});
