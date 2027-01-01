$(function () {
    const form = document.getElementById('noteCreateForm');
    const content = document.getElementById('Content');
    const encoding = form.elements.Encoding;
    const editor = document.getElementById('rich-editor');
    const canvas = editor.querySelector('.az-azunt-editor-canvas');
    const source = editor.querySelector('[data-azunt-source]');
    const error = document.getElementById('content-error');
    const length = document.getElementById('create-length');
    const file = document.getElementById('create-file');
    const filename = document.getElementById('create-filename');
    const clearFile = document.getElementById('clear-file');
    const submit = form.querySelector('[type="submit"]');
    const submitLabel = submit.textContent;
    const reminder = $('#autosaveReminderModal');
    const minute = 60000;
    let warningTimer;
    let registrationTimer;

    function updateFields() {
        length.textContent = editor.hidden ? Array.from(content.value).length.toLocaleString('ko-KR') + '자' : '';
        filename.textContent = file.files[0]?.name ?? '선택한 파일 없음';
        clearFile.hidden = !file.files.length;
    }

    function stopTimers() {
        clearTimeout(warningTimer);
        clearTimeout(registrationTimer);
    }

    function scheduleRegistration(event) {
        if (event && editor.contains(event.target) && !canvas.contains(event.target) && event.target !== source) return;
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

    // HTML 모드에서는 Azunt.Editor의 MVC 필드만 Content로 제출합니다.
    if (window.AzuntEditor && canvas && AzuntEditor.mount('note-editor')) {
        // 편집기 내부의 contenteditable과 도구 입력은 일반 폼 검증 대상이 아닙니다.
        const validator = $(form).data('validator');
        if (validator) validator.settings.ignore += ', #rich-editor *';

        const value = editor.querySelector('[data-azunt-value]');
        canvas.setAttribute('aria-labelledby', 'content-label');
        canvas.setAttribute('aria-describedby', error.id);
        canvas.setAttribute('aria-required', 'true');
        encoding.querySelector('[value="Html"]').textContent = '서식 편집기';
        let previous = encoding.value;
        let plainSnapshot;

        function switchMode(event) {
            const rich = encoding.value === 'Html';
            if (rich) {
                if (previous === 'Html') {
                    AzuntEditor.setHtml('note-editor', content.value);
                } else if (previous === 'Mixed') {
                    AzuntEditor.setHtml('note-editor', content.value.replaceAll('\n', '<br>'));
                } else if (content.value !== plainSnapshot) {
                    const text = document.createElement('div');
                    text.textContent = content.value;
                    AzuntEditor.setHtml('note-editor', text.innerHTML.replaceAll('\n', '<br>'));
                }
            } else if (!editor.hidden) {
                const html = AzuntEditor.getHtml('note-editor');
                if (encoding.value === 'Mixed') {
                    content.value = html;
                } else {
                    // 단순히 형식을 왕복한 경우 기존 서식과 표를 유지합니다.
                    const preview = document.createElement('div');
                    preview.innerHTML = html;
                    preview.querySelectorAll('br').forEach(br => br.replaceWith('\n'));
                    preview.querySelectorAll('p,div,li,tr,h1,h2,h3,pre').forEach(block => block.append('\n'));
                    plainSnapshot = preview.textContent.trimEnd();
                    content.value = plainSnapshot;
                }
            }
            previous = encoding.value;
            content.hidden = content.disabled = rich;
            editor.hidden = editor.disabled = !rich;
            if (event) {
                clearEditorError();
                error.classList.remove('field-validation-error');
            }
            updateFields();
        }

        if (!content.value && !error.textContent.trim()) encoding.value = 'Html';
        encoding.addEventListener('change', switchMode);
        switchMode();

        function clearEditorError() {
            error.textContent = '';
            canvas.removeAttribute('aria-invalid');
        }
        canvas.addEventListener('input', clearEditorError);
        source.addEventListener('input', clearEditorError);

        form.addEventListener('submit', event => {
            if (editor.hidden) return;
            // Azunt.Editor가 캡처 단계에서 최신 HTML을 동기화한 뒤 검사합니다.
            const documentBody = document.createElement('template');
            documentBody.innerHTML = value.value;
            if (documentBody.content.textContent.trim() || documentBody.content.querySelector('img,table,hr,input')) return;

            event.preventDefault();
            error.classList.add('field-validation-error');
            error.textContent = '내용을 작성해 주세요.';
            canvas.setAttribute('aria-invalid', 'true');
            if (!form.querySelector('.input-validation-error')) {
                (source.hidden ? canvas : source).focus();
            }
        });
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
        submit.textContent = submit.dataset.busyLabel || '등록 중…';
    });

    window.addEventListener('pageshow', () => {
        submit.disabled = false;
        submit.textContent = submitLabel;
        updateFields();
    });
    updateFields();
});
