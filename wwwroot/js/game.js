// Игровое поле. Сервер — источник истины: клиент не считает результат и не генерирует наборы,
// а только отправляет расстановку и показывает полученное состояние.
(() => {
    'use strict';

    const root = document.getElementById('game');
    const slotsEl = document.getElementById('game-slots');
    const poolEl = document.getElementById('game-pool');
    const checkButton = document.getElementById('game-check');
    const messageEl = document.getElementById('game-message');
    const timerEl = document.getElementById('game-timer');
    const token = document.querySelector('input[name="__RequestVerificationToken"]').value;

    const endReasons = {
        TimeExpired: 'Время вышло.',
        Banned: 'Игра завершена: аккаунт забанен.',
        Deleted: 'Игра завершена: аккаунт удалён.',
        RoleChanged: 'Игра завершена: роль аккаунта изменена.',
    };

    let state;
    let slots = [];
    let selected = null; // { value, slot }: slot — индекс ячейки или null, если число из набора.
    let dragging = null;
    let busy = false;
    let timeLeftAtReceipt = 0;
    let receivedAt = 0;
    let timerExpired = false;
    let timerId = 0;

    // Оставшееся время — от серверных ServerTime и Deadline плюс прошедшее локально, без часов компьютера.
    const timeLeft = () => timeLeftAtReceipt - (performance.now() - receivedAt);

    function applyState(next, keepArrangement) {
        state = next;
        timeLeftAtReceipt = parseTime(next.deadline) - parseTime(next.serverTime);
        receivedAt = performance.now();
        if (!keepArrangement) {
            slots = new Array(next.numbers.length).fill(null);
        }

        selected = null;
        document.getElementById('game-solved').textContent = next.solvedCount;
        document.getElementById('game-mistakes').textContent = next.mistakeCount;
        document.getElementById('game-score').textContent = next.score;
        if (next.isFinished) {
            showResult();
            return;
        }

        render();
        tick();
    }

    // Состояние из другой вкладки или после потери ответа: расстановку сохраняем, если набор тот же.
    function syncState(next) {
        // Запоздавший GET мог уйти до принятого ответа: устаревшее состояние той же игры не показываем.
        if (next.sessionId === state.sessionId && (next.version < state.version || (state.isFinished && !next.isFinished))) {
            return;
        }

        const same = next.numbers.length === slots.length && slots.every(v => v === null || next.numbers.includes(v));
        applyState(next, same);
    }

    function render() {
        const focused = document.activeElement;
        const focusSlot = focused?.dataset.slot;
        const focusValue = focused?.dataset.value;
        const placed = new Set(slots.filter(v => v !== null));

        slotsEl.replaceChildren(...slots.map((value, i) => {
            const cell = button('game-slot', value ?? '');
            cell.dataset.slot = i;
            cell.classList.toggle('filled', value !== null);
            cell.classList.toggle('game-selected', selected?.slot === i);
            cell.draggable = value !== null;
            cell.setAttribute('aria-label', `Ячейка ${i + 1}: ${value ?? 'пусто'}`);
            return cell;
        }));

        poolEl.replaceChildren(...state.numbers.filter(v => !placed.has(v)).map(value => {
            const number = button('game-number', value);
            number.dataset.value = value;
            number.classList.toggle('game-selected', selected?.slot === null && selected.value === value);
            number.draggable = true;
            number.setAttribute('aria-pressed', String(selected?.slot === null && selected.value === value));
            return number;
        }));

        const selector = focusSlot !== undefined ? `[data-slot="${focusSlot}"]`
            : focusValue !== undefined ? `[data-value="${focusValue}"]` : null;
        if (selector) {
            (root.querySelector(selector) ?? poolEl).focus();
        }

        checkButton.disabled = busy || timerExpired || slots.includes(null);
    }

    function button(className, text) {
        const element = document.createElement('button');
        element.type = 'button';
        element.className = className;
        element.textContent = text;
        return element;
    }

    // Перемещение числа: в ячейку (занятое число меняется местами или возвращается в набор) или в набор (toSlot = null).
    function move(value, fromSlot, toSlot) {
        if (toSlot === null) {
            if (fromSlot !== null) {
                slots[fromSlot] = null;
            }
        } else {
            const displaced = slots[toSlot];
            slots[toSlot] = value;
            if (fromSlot !== null) {
                slots[fromSlot] = displaced;
            }
        }

        selected = null;
        render();
    }

    function canInteract() {
        return !busy && !timerExpired && !state.isFinished;
    }

    root.addEventListener('click', event => {
        if (!canInteract()) {
            return;
        }

        const target = event.target;
        if (target.dataset.slot !== undefined) {
            const i = Number(target.dataset.slot);
            if (selected) {
                move(selected.value, selected.slot, i);
            } else if (slots[i] !== null) {
                selected = { value: slots[i], slot: i };
                render();
            }
        } else if (target.dataset.value !== undefined) {
            const value = Number(target.dataset.value);
            selected = selected?.slot === null && selected.value === value ? null : { value, slot: null };
            render();
        } else if (target === poolEl && selected && selected.slot !== null) {
            move(selected.value, selected.slot, null);
        }
    });

    root.addEventListener('keydown', event => {
        if (!canInteract()) {
            return;
        }

        const target = event.target;
        if (event.key === 'Escape' && selected) {
            selected = null;
            render();
        } else if ((event.key === 'Delete' || event.key === 'Backspace') && target.dataset.slot !== undefined) {
            const i = Number(target.dataset.slot);
            if (slots[i] !== null) {
                event.preventDefault();
                move(slots[i], i, null);
            }
        } else if ((event.key === 'Enter' || event.key === ' ') && target === poolEl) {
            event.preventDefault();
            poolEl.click();
        }
    });

    root.addEventListener('dragstart', event => {
        const target = event.target;
        if (!canInteract()) {
            event.preventDefault();
            return;
        }

        dragging = target.dataset.slot !== undefined
            ? { value: slots[Number(target.dataset.slot)], slot: Number(target.dataset.slot) }
            : { value: Number(target.dataset.value), slot: null };
        event.dataTransfer.effectAllowed = 'move';
        event.dataTransfer.setData('text/plain', String(dragging.value));
    });

    const dropTarget = element => element.closest?.('.game-slot, .game-pool');

    root.addEventListener('dragover', event => {
        const target = dragging && dropTarget(event.target);
        if (target) {
            event.preventDefault();
            target.classList.add('game-drop-target');
        }
    });

    root.addEventListener('dragleave', event => dropTarget(event.target)?.classList.remove('game-drop-target'));

    root.addEventListener('drop', event => {
        const target = dragging && dropTarget(event.target);
        if (target) {
            event.preventDefault();
            const from = dragging;
            dragging = null;
            move(from.value, from.slot, target === poolEl ? null : Number(target.dataset.slot));
        }
    });

    root.addEventListener('dragend', () => {
        dragging = null;
        root.querySelectorAll('.game-drop-target').forEach(e => e.classList.remove('game-drop-target'));
    });

    checkButton.addEventListener('click', check);

    async function check() {
        if (!canInteract() || slots.includes(null)) {
            return;
        }

        busy = true;
        render();
        // Повторная отправка после сетевой ошибки идёт с той же версией: версия меняется только от ответа сервера.
        const body = { sessionId: state.sessionId, expectedVersion: state.version, arrangement: slots };
        try {
            const next = await fetchState(root.dataset.answerUrl, {
                method: 'POST',
                headers: { 'Content-Type': 'application/json', RequestVerificationToken: token },
                body: JSON.stringify(body),
            });
            busy = false;
            if (next) {
                handleAnswer(next);
            }
        } catch {
            busy = false;
            showMessage('Не удалось связаться с сервером. Восстанавливаем состояние…', 'warning');
            if (await refresh()) {
                showMessage('Состояние восстановлено с сервера. Проверьте ряд и повторите.', 'warning');
            } else {
                showMessage('Нет связи с сервером. Повторите проверку.', 'danger');
                render();
            }
        }
    }

    function handleAnswer(next) {
        // Изменение очков берём из ответа сервера: он учитывает множитель уровня и нижнюю границу 0.
        const points = next.score - state.score;
        switch (next.outcome) {
            case 'Correct': {
                applyState(next, false);
                const bonus = next.bonusSeconds > 0 ? `, +${next.bonusSeconds} с` : '';
                showMessage(`Верно! Очки: +${points}${bonus}. Новый набор.`, 'success');
                break;
            }
            case 'WrongOrder': {
                applyState(next, true);
                const penalty = next.penaltySeconds > 0 ? ` и −${next.penaltySeconds} с` : '';
                showMessage(`Неверный порядок: +1 ошибка, очки: −${-points}${penalty}. Исправьте ряд.`, 'danger');
                break;
            }
            case 'InvalidComposition':
                applyState(next, false);
                showMessage('Числа не совпали с набором на сервере. Показан актуальный набор.', 'warning');
                break;
            case 'Stale':
                syncState(next);
                showMessage('Игра изменилась в другой вкладке — показано актуальное состояние.', 'warning');
                break;
            default:
                applyState(next, false);
        }
    }

    // Подтверждённое сервером состояние; false — сервер недоступен.
    async function refresh() {
        try {
            const next = await fetchState(root.dataset.stateUrl);
            if (next) {
                syncState(next);
            }

            return true;
        } catch {
            return false;
        }
    }

    // null — страница перезагружается (выход из аккаунта, игра не найдена).
    async function fetchState(url, init) {
        const response = await fetch(url, { ...init, credentials: 'same-origin', headers: { Accept: 'application/json', ...init?.headers } });
        // Перенаправление на вход (cookie отозвана) или чужая/исчезнувшая игра — пусть решит сервер.
        if (response.redirected || response.status === 404 || response.status === 401 || response.status === 403) {
            location.reload();
            return null;
        }

        const state = (response.headers.get('Content-Type') ?? '').includes('json') ? await response.json() : null;
        if (!state?.sessionId) {
            throw new Error(`HTTP ${response.status}`);
        }

        return state;
    }

    // Сервер отдаёт микросекунды, а Date.parse надёжно понимает только миллисекунды.
    const parseTime = text => Date.parse(text.replace(/(\.\d{3})\d+/, '$1'));

    function tick() {
        const left = Math.max(0, timeLeft());
        const seconds = Math.ceil(left / 1000);
        timerEl.textContent = `${Math.floor(seconds / 60)}:${String(seconds % 60).padStart(2, '0')}`;
        timerEl.classList.toggle('game-timer-low', seconds <= 10);
        if (left === 0 && !timerExpired && !state.isFinished) {
            timerExpired = true;
            render();
            awaitResult();
        }
    }

    // После таймера итог подтверждает сервер; пока он считает игру идущей (задержка сети), спрашиваем снова.
    async function awaitResult() {
        showMessage('Время вышло. Получаем итог…', 'info');
        while (!state.isFinished) {
            const ok = await refresh();
            if (state.isFinished) {
                return;
            }

            if (!ok) {
                showMessage('Время вышло. Нет связи с сервером, повторяем запрос итога…', 'warning');
            }

            if (timeLeft() > 0) {
                timerExpired = false;
                render();
                return;
            }

            await new Promise(resolve => setTimeout(resolve, 2000));
        }
    }

    function showResult() {
        clearInterval(timerId);
        timerEl.textContent = '0:00';
        document.getElementById('game-board').hidden = true;
        messageEl.replaceChildren();
        messageEl.className = 'mt-3';
        document.getElementById('game-result-text').textContent =
            `${endReasons[state.endReason] ?? ''} Решено заданий: ${state.solvedCount}. Ошибок: ${state.mistakeCount}. Очки: ${state.score}.`;
        const result = document.getElementById('game-result');
        result.hidden = false;
        result.tabIndex = -1;
        result.focus();
    }

    function showMessage(text, kind) {
        messageEl.className = `mt-3 alert alert-${kind}`;
        messageEl.textContent = text;
    }

    // Вернувшись на вкладку, подтягиваем состояние: игра могла продолжиться в другой вкладке.
    document.addEventListener('visibilitychange', () => {
        if (document.visibilityState === 'visible' && canInteract()) {
            refresh();
        }
    });

    poolEl.tabIndex = 0;
    timerId = setInterval(() => state.isFinished || tick(), 250);
    applyState(JSON.parse(document.getElementById('game-state').textContent), false);
})();
