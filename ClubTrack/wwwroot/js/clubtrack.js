import { action, addRoute, badge, brand, canRegister, date, end, escape, eventFilter, hasRegistration, label, link, shell, start, status, when } from './views.js';

const root = document.querySelector('#root');
const dialog = document.querySelector('#dialog');
const notification = document.querySelector('#notification');
const state = { session: null, data: null };
const isAdmin = () => state.session.user?.role === 'Admin';
const isClubAdmin = () => state.session.user?.role === 'ClubAdministrator';
const managesEvents = () => isAdmin() || isClubAdmin();
const findEvent = id => state.data.events.find(event => event.clubEventId === id);
const findRegistration = id => state.data.registrations.find(registration => registration.registrationId === id);

async function api(path, method = 'GET', body) {
  const headers = { Accept: 'application/json' };
  if (method !== 'GET') headers['X-CSRF-TOKEN'] = state.session.csrf;
  if (body !== undefined) headers['Content-Type'] = 'application/json';
  const response = await fetch('/api' + path, {
    method, headers, body: body === undefined ? undefined : JSON.stringify(body), cache: 'no-store'
  });
  if (response.status === 204) return null;
  const result = await response.json().catch(() => ({}));
  if (!response.ok) {
    const fallback = { 400: 'Check the information you entered.', 401: 'Please sign in again.', 403: 'You do not have permission for this action.', 404: 'This record is no longer available.' };
    const error = new Error(result.error || fallback[response.status] || 'ClubTrack could not complete the request. Try again.');
    error.code = result.code;
    error.field = result.field;
    error.fields = result.errors;
    throw error;
  }
  return result;
}

function notify(text, title = 'ClubTrack') {
  notification.querySelector('#notification-title').textContent = title;
  notification.querySelector('#notification-message').textContent = text;
  if (!notification.open) notification.showModal();
}

function field(title, key, value = '', options = {}) {
  const { type = 'text', max, min, required = true, wide = false, values, placeholder, disabled, autocomplete, hint } = options;
  const name = `name="${key}"${required ? ' required' : ''}${disabled ? ' disabled' : ''}`;
  const attributes = [
    max ? `${type === 'number' ? 'max' : 'maxlength'}="${max}"` : '',
    min ? `${type === 'number' ? 'min' : 'minlength'}="${min}"` : '',
    placeholder ? `placeholder="${escape(placeholder)}"` : '',
    autocomplete ? `autocomplete="${autocomplete}"` : ''
  ].join(' ');
  let control;
  if (values) {
    control = `<select ${name}><option value="">Select…</option>${values.map(([id, text]) =>
      `<option value="${escape(id)}"${String(id) === String(value) ? ' selected' : ''}>${escape(text)}</option>`
    ).join('')}</select>`;
  } else if (type === 'textarea') {
    control = `<textarea ${name} ${attributes}>${escape(value)}</textarea>`;
  } else {
    control = `<input type="${type}" ${name} ${attributes} value="${escape(value)}">`;
  }
  return `<div class="form-field${wide ? ' wide' : ''}">
    <label><span>${escape(title)}</span>${control}${hint ? `<small class="field-hint">${escape(hint)}</small>` : ''}</label>
    <small class="field-error" hidden></small>
  </div>`;
}

const passwordField = (editing = false) => field(editing ? 'New password (optional)' : 'Password', 'password', '', {
  type: 'password', min: 6, max: 300, wide: true, required: !editing, autocomplete: 'new-password',
  hint: 'Use at least 6 characters.'
});

function authPage() {
  if (state.session.needsSetup) return 'setup';
  if (location.hash === '#admin-login') return 'admin';
  if (location.hash === '#student-signup') return 'signup';
  return 'login';
}

const authTitles = { setup: 'Set up ClubTrack', admin: 'Administrator sign in', signup: 'Student sign up', login: 'Sign in' };

function authScreen(page) {
  const { demo } = state.session;
  const setup = page === 'setup';
  const signup = page === 'signup';
  const admin = page === 'admin';
  const loginFields = `${page === 'login' ? field('Account type', 'role', 'Student', { values: [['Student', 'Student'], ['ClubAdministrator', 'Club Administrator']] }) : ''}
    ${field('Email', 'email', '', { type: 'email', max: 50, autocomplete: 'username' })}
    ${setup ? field('Phone number', 'phoneNum', '', { type: 'tel', max: 11 }) + passwordField()
      : field('Password', 'password', '', { type: 'password', max: 300, autocomplete: 'current-password' })}`;
  return `<div class="auth">
    <div class="auth-brand">${brand()}<h1>Campus club<br>events</h1><p>Browse events, manage registrations and keep track of who took part.</p></div>
    <main class="auth-body" id="main-content" tabindex="-1"><section class="panel auth-card${signup ? ' auth-card-wide' : ''}">
      <h2>${authTitles[page]}</h2>
      ${setup ? '<p class="muted">Create the first administrator account to start managing students, clubs and events.</p>' : ''}
      <form id="auth-form" class="form">
        ${signup ? `<div class="form-grid">${studentFields()}</div>` : loginFields}
        <p class="error" role="alert" tabindex="-1" hidden></p>
        <button class="button primary" type="submit">${setup ? 'Create administrator' : signup ? 'Create student account' : 'Sign in'}</button>
      </form>
      ${demo && (page === 'login' || admin) ? `<div><p class="eyebrow">Local demo</p><div class="actions">
        ${admin ? action('Demo administrator', 'demo-login', 'Admin')
          : action('Demo club administrator', 'demo-login', 'ClubAdministrator') + action('Demo student', 'demo-login', 'Student')}
      </div></div>` : ''}
      ${setup ? '' : `<nav class="auth-links" aria-label="Account links">
        ${page === 'login'
          ? '<a href="#student-signup">Student sign up</a><a href="#admin-login">Admin login</a>'
          : '<a href="#login">Back to sign in</a>'}
      </nav>`}
    </section></main>
  </div>`;
}

function route() {
  const [path, query = ''] = location.hash.slice(1).split('?');
  const [name, section] = path.split('/');
  const params = new URLSearchParams(query);
  const allowed = ['overview', 'clubs', 'events', 'registrations', 'feedback',
    ...(isAdmin() ? ['students'] : []), ...(managesEvents() ? ['attendance', 'report'] : ['profile'])];
  const addPages = ['registrations', ...(isAdmin() ? ['students', 'clubs'] : []),
    ...(managesEvents() ? ['events', 'attendance'] : ['feedback'])];
  const editPages = managesEvents() ? ['students', 'clubs', 'events', 'registrations'] : ['profile'];
  const page = allowed.includes(name) ? name : 'overview';
  return { page, adding: section === 'add' && addPages.includes(page),
    editing: section === 'edit' && editPages.includes(page), params };
}

function render() {
  if (!state.session?.user) {
    const page = authPage();
    document.title = authTitles[page] + ' | ClubTrack';
    root.innerHTML = authScreen(page);
    if (page === 'signup' || page === 'setup') bindFieldValidation(root.querySelector('#auth-form'));
    return;
  }
  const view = route();
  const options = view.editing ? editOptions(view) : view.adding ? addOptions(view) : undefined;
  document.title = (options?.title ?? label[view.page]) + ' | ClubTrack';
  root.innerHTML = shell(view, state.data, state.session.user, state.session.demo, options);
  const nav = root.querySelector('.sidebar nav');
  const activeItem = nav?.querySelector('[aria-current="page"]');
  if (activeItem && nav.scrollWidth > nav.clientWidth) {
    nav.scrollLeft = activeItem.getBoundingClientRect().left - nav.getBoundingClientRect().left
      - (nav.clientWidth - activeItem.offsetWidth) / 2;
  }

  const form = root.querySelector('#record-form');
  if (form) bindSave(form, options, () => {
    if (!form.isConnected) return false;
    history.replaceState(null, '', '#' + options.returnRoute);
  });
}

function editOptions(view) {
  const { page, params } = view;
  const id = params.get('id');
  if (page === 'clubs') {
    const club = state.data.clubs.find(item => item.clubId === id);
    return club ? { ...clubOptions(club), returnRoute: page }
      : { title: 'Edit club', returnRoute: page, message: 'This club is no longer available.' };
  }
  if (page === 'events') {
    const title = 'Edit event';
    const clubId = params.get('club');
    const returnRoute = clubId ? `events?club=${encodeURIComponent(clubId)}` : page;
    const event = findEvent(id);
    if (!event) return { title, returnRoute, message: 'This event is no longer available.' };
    return {
      title, returnRoute, fields: eventFields(event),
      url: editUrl('events', id), method: 'PUT', success: 'Event updated.'
    };
  }
  if (page === 'registrations') {
    const title = 'Edit registration';
    const eventId = params.get('event');
    const returnRoute = eventId ? eventFilter(page, eventId) : page;
    const registration = findRegistration(id);
    if (!registration) return { title, returnRoute, message: 'This registration is no longer available.' };
    if (registration.attendance || registration.feedback)
      return { title, returnRoute, message: 'This registration has attendance or feedback and cannot be edited.' };
    return { ...registrationOptions('', registration), returnRoute };
  }
  return studentEditOptions(view);
}

function addOptions({ page, params }) {
  const eventId = params.get('event');
  const returnRoute = ['registrations', 'attendance', 'feedback'].includes(page) && eventId ? eventFilter(page, eventId) : page;
  const registration = findRegistration(params.get('registration'));

  switch (page) {
    case 'students': return { ...studentOptions(), returnRoute };
    case 'clubs': return { ...clubOptions(), returnRoute };
    case 'events': {
      const clubId = params.get('club');
      const club = state.data.clubs.find(item => item.clubId === clubId);
      const title = 'Add event';
      if (!state.data.clubs.length) {
        return { title, returnRoute, message: 'Create a club before scheduling an event.', nextLink: link('Go to clubs', 'clubs') };
      }
      return { title, returnRoute: club ? `events?club=${encodeURIComponent(clubId)}` : returnRoute,
        fields: eventFields(undefined, club?.clubId), url: '/events', success: 'Event created.' };
    }
    case 'registrations':
      return { ...registrationOptions(params.get('selectedEvent') || eventId), returnRoute };
    case 'attendance': {
      const title = 'Record attendance';
      if (!registration) return { title, returnRoute, message: 'Select a registration from the attendance list.' };
      if (registration.attendance) return { title, returnRoute, message: 'Attendance has already been recorded for this registration.' };
      if (start(findEvent(registration.clubEventId)) > state.data.now)
        return { title, returnRoute, message: 'Attendance opens when the event starts.' };
      return { ...attendanceOptions(registration), returnRoute };
    }
    case 'feedback': {
      const title = 'Rate event';
      if (!registration) return { title, returnRoute, message: 'Select an eligible event from the feedback list.' };
      if (registration.feedback) return { title, returnRoute, message: 'Feedback has already been submitted for this event.' };
      if (registration.attendance?.status !== 'Present' || end(findEvent(registration.clubEventId)) > state.data.now)
        return { title, returnRoute, message: 'You can rate an event after it ends if your attendance is marked Present.' };
      return { ...feedbackOptions(registration), returnRoute };
    }
  }
}

async function startApp() {
  state.session = await api('/session');
  state.data = state.session.user ? await api('/workspace') : null;
  render();
}

function getForm(form) {
  const body = Object.fromEntries(new FormData(form));
  for (const input of form.querySelectorAll('input[type=number], select[name=rating]')) {
    if (input.name in body) body[input.name] = Number(body[input.name]);
  }
  for (const input of form.querySelectorAll('input[type=time]')) {
    if (body[input.name]?.length === 5) body[input.name] += ':00';
  }
  return body;
}

function displayError(parent, error) {
  const area = parent.querySelector('.error');
  area.textContent = error.message;
  area.hidden = false;
  area.focus?.();
}

function setFieldError(input, message) {
  const area = input.closest('.form-field').querySelector('.field-error');
  area.id = `${input.form.id}-${input.name}-error`;
  area.textContent = message;
  area.hidden = !message;
  if (message) {
    input.setAttribute('aria-invalid', 'true');
    input.setAttribute('aria-describedby', area.id);
  } else {
    input.removeAttribute('aria-invalid');
    input.removeAttribute('aria-describedby');
  }
}

function fieldValidationMessage(input) {
  const title = input.labels[0].querySelector('span').textContent;
  if (!input.validity.badInput && input.required && !input.value.trim()) return `${title} is required.`;
  if (input.validity.typeMismatch && input.type === 'email') return 'Enter a valid email address.';
  if (input.validity.tooShort) return `Use at least ${input.minLength} characters.`;
  return input.validationMessage;
}

function bindFieldValidation(form) {
  form.noValidate = true;
  form.addEventListener('input', ({ target }) => {
    if (target.hasAttribute('aria-invalid')) setFieldError(target, fieldValidationMessage(target));
  });
}

function validateFields(form) {
  let firstInvalid;
  for (const input of form.elements) {
    if (!input.willValidate || !input.name) continue;
    const message = fieldValidationMessage(input);
    setFieldError(input, message);
    if (message) firstInvalid ??= input;
  }
  firstInvalid?.focus();
  return !firstInvalid;
}

function showFieldErrors(form, error) {
  let firstInvalid;
  const errors = error.field ? { [error.field]: [error.message] } : error.fields;
  for (const [key, messages] of Object.entries(errors ?? {})) {
    const name = key.replace(/^\$\./, '').toLowerCase();
    const input = [...form.elements].find(control => control.willValidate && control.name && control.name.toLowerCase() === name);
    if (!input || !messages[0]) continue;
    setFieldError(input, messages[0]);
    firstInvalid ??= input;
  }
  firstInvalid?.focus();
  return Boolean(firstInvalid);
}

async function authenticate(payload, setupForm = false) {
  if (setupForm) {
    await api('/setup', 'POST', payload);
    state.session = await api('/session');
  }
  await api('/login', 'POST', { ...payload, role: setupForm ? 'Admin' : payload.role });
  history.replaceState(null, '', '#overview');
  await startApp();
}

function modal(title, content, footer, form = false) {
  const header = `<div class="dialog-header"><h2 id="dialog-title">${escape(title)}</h2>
    <button class="close" type="button" data-action="close-dialog" aria-label="Close">×</button></div>`;
  const markup = `${header}<div class="dialog-body">${content}</div><div class="dialog-footer">${footer}</div>`;
  dialog.innerHTML = form ? `<form id="dialog-form">${markup}</form>` : markup;
  if (!dialog.open) dialog.showModal();
}

function editForm(options) {
  const { title, fields = '', intro = '', url, method = 'POST', success, submit = 'Save', remove = false } = options;
  if (options.message) {
    modal(title, `<p>${escape(options.message)}</p>`, action('Close', 'close-dialog'));
    return;
  }
  modal(title, `${intro ? `<p>${escape(intro)}</p>` : ''}${fields ? `<div class="form-grid">${fields}</div>` : ''}
    <p class="error" role="alert" tabindex="-1" hidden></p>`, `${action('Cancel', 'close-dialog')}
    <button type="submit" class="button ${remove ? 'danger' : 'primary'}">${escape(submit)}</button>`, true);
  bindSave(dialog.querySelector('form'), { url, method, success, remove, setup: options.setup }, () => dialog.close());
}

function bindSave(form, { url, method = 'POST', success, remove = false, setup }, onSaved) {
  setup?.(form);
  if (!remove) bindFieldValidation(form);
  form.addEventListener('submit', async event => {
    event.preventDefault();
    form.querySelector('.error').hidden = true;
    if (!remove && !validateFields(form)) return;
    const button = form.querySelector('button[type=submit]');
    const label = button.textContent;
    button.disabled = true;
    button.textContent = remove ? 'Removing…' : 'Saving…';
    const payload = remove ? undefined : getForm(form);
    try {
      await api(url, method, payload);
    } catch (error) {
      if (remove && form.isConnected) {
        dialog.close();
        notify(error.message, 'Action could not be completed');
        return;
      }
      button.disabled = false;
      button.textContent = label;
      if (!remove && showFieldErrors(form, error)) return;
      if (error.code === 'already_registered' && !managesEvents() && form.isConnected) {
        notify(error.message, 'Already registered');
      } else {
        displayError(form, error);
      }
      return;
    }
    let message = typeof success === 'function' ? success(payload) : success;
    try {
      state.data = await api('/workspace');
    } catch {
      message += ' Refresh the page to see the changes.';
    }
    if (onSaved() !== false) {
      render();
      document.querySelector('#main-content')?.focus({ preventScroll: true });
    }
    notify(message);
  });
}

const editUrl = (path, id) => id ? `/${path}/${encodeURIComponent(id)}` : `/${path}`;
const method = id => id ? 'PUT' : 'POST';

function studentFields(data) {
  const editing = Boolean(data);
  return field('Student number', 'studentId', data?.studentId, { max: 10, disabled: editing, hint: editing ? '' : 'For example, 26PMD00001.' }) +
    field('Programme', 'programme', data?.programme, { max: 5, placeholder: 'DIT' }) +
    field('Full name', 'studentName', data?.studentName, { max: 50, wide: true }) +
    field('Email', 'email', data?.email, { type: 'email', max: 50 }) +
    field('Phone number', 'phoneNum', data?.phoneNum, { type: 'tel', max: 11 }) + passwordField(editing);
}

function studentOptions() {
  return {
    title: 'Add student', fields: studentFields(), url: '/students', success: 'Student added.'
  };
}

function studentEditOptions({ page, params }) {
  const profile = page === 'profile';
  const id = profile ? state.session.user.id : params.get('student');
  const student = state.data.students.find(item => item.studentId === id);
  const title = profile ? 'Edit profile' : 'Edit student';
  if (!student) return { title, returnRoute: page, message: profile ? 'Your profile is unavailable.' : 'This student is no longer available.' };

  return {
    title, returnRoute: page, fields: studentFields(student),
    url: profile ? '/profile' : editUrl('students', id),
    method: 'PUT', success: profile ? 'Profile updated.' : 'Student updated.'
  };
}

function clubOptions(data) {
  const id = data?.clubId;
  return {
    title: data ? 'Edit club' : 'Add club',
    intro: data ? 'Club ID · ' + data.clubId : 'The Club ID is assigned when you save.',
    fields: field('Club name', 'clubName', data?.clubName, { max: 100, wide: true }) +
      field('Super advisor', 'superAdvisor', data?.superAdvisor, { max: 50, wide: true }) +
      field('Club administrator login email', 'clubEmail', data?.email, {
        disabled: true, required: false, wide: true, placeholder: 'Generated from the advisor name'
      }) +
    field('Description', 'description', data?.description, { type: 'textarea', max: 300, wide: true }) +
      (isAdmin() ? passwordField(Boolean(data)) : ''),
    url: editUrl('clubs', id), method: method(id), success: data ? 'Club updated.' : 'Club added.',
    setup: isAdmin() && !data?.email ? bindClubEmailPreview : undefined
  };
}

function bindClubEmailPreview(form) {
  const input = form.elements.namedItem('superAdvisor');
  const email = form.elements.namedItem('clubEmail');
  let previewTimer;
  async function showPreview(name) {
    try {
      const preview = await api('/clubs/email-preview?advisor=' + encodeURIComponent(name));
      if (input.isConnected && input.value.trim() === name) email.value = preview.email;
    } catch {
      // Saving recalculates the address on the server.
    }
  }
  input.addEventListener('input', () => {
    clearTimeout(previewTimer);
    email.value = '';
    const name = input.value.trim();
    if (name) previewTimer = setTimeout(() => showPreview(name), 200);
  });
}

function eventFields(data, selectedClubId) {
  const today = state.data.now.slice(0, 10);
  const clubId = data?.clubId ?? selectedClubId ?? (isClubAdmin() ? state.session.user.id : '');
  return field('Event title', 'title', data?.title, { max: 100, wide: true }) +
      field('Organising club', 'clubId', clubId, { values: state.data.clubs.map(club => [club.clubId, club.clubName]), wide: true }) +
      field('Venue', 'venue', data?.venue, { max: 100 }) + field('Capacity', 'capacity', data?.capacity, { type: 'number', min: 1, max: 2147483647 }) +
      field('Start date', 'eventDate', data?.eventDate || today, { type: 'date' }) +
      field('Start time', 'startTime', data?.startTime.slice(0, 5), { type: 'time' }) +
      field('End date', 'endDate', data?.endDate || today, { type: 'date' }) +
      field('End time', 'endTime', data?.endTime.slice(0, 5), { type: 'time' }) +
      field('Registration deadline', 'registrationDeadline', data?.registrationDeadline || today, { type: 'date', wide: true }) +
      field('Description', 'description', data?.description, { type: 'textarea', max: 300, wide: true });
}

function registrationOptions(eventId, existing) {
  const admin = managesEvents();
  const title = existing ? 'Edit registration' : admin ? 'Register a student' : 'Register for an event';
  if (!admin && eventId && hasRegistration(state.data, eventId))
    return { title, message: alreadyRegistered(eventId) };

  const relevantEvents = state.data.events.filter(event => {
    if (event.clubEventId === existing?.clubEventId) return true;
    if (!canRegister(event, state.data.now)) return false;
    return admin || !hasRegistration(state.data, event.clubEventId);
  });
  if (!relevantEvents.length) return { title, message: 'There are no available events to register for.' };
  if (isAdmin() && !state.data.students.length)
    return { title, message: 'Add a student before registering them for an event.' };
  const studentField = isClubAdmin()
    ? field('Student number', 'studentId', existing?.studentId, { max: 10, wide: true, placeholder: '26PMD00001' })
    : isAdmin() ? field('Student', 'studentId', existing?.studentId, {
      wide: true, values: state.data.students.map(student => [student.studentId, `${student.studentName} · ${student.studentId}`])
    }) : '';
  return {
    title,
    fields: studentField + field('Event', 'clubEventId', existing?.clubEventId || eventId, {
      wide: true, values: relevantEvents.map(event => [event.clubEventId, `${event.title} · ${date(event.eventDate)}`])
    }),
    url: editUrl('registrations', existing?.registrationId), method: method(existing?.registrationId),
    success: existing ? 'Registration updated.' : admin ? 'Registration confirmed.'
      : ({ clubEventId }) => `You are registered for ${findEvent(clubEventId)?.title ?? 'this event'}.`,
    submit: existing ? 'Save' : 'Register'
  };
}

function alreadyRegistered(id) {
  return `You have already registered for ${findEvent(id)?.title ?? 'this event'}.`;
}

function eventDetails(id) {
  const event = findEvent(id);
  if (!event) return;
  const registered = !managesEvents() && hasRegistration(state.data, id);
  modal(event.title, `<div class="actions">${badge(...status(event, state.data.now))}${registered ? badge('Registered', 'open') : ''}</div>
    ${registered ? `<p>${escape(alreadyRegistered(id))}</p>` : ''}
    <p>${escape(event.description)}</p><dl class="detail-list">
    <div><dt>Organising club</dt><dd>${escape(event.clubName)}</dd></div>
    <div><dt>Venue</dt><dd>${escape(event.venue)}</dd></div>
    <div><dt>Schedule</dt><dd>${escape(when(event))} MYT</dd></div>
    <div><dt>Registration deadline</dt><dd>${date(event.registrationDeadline, { day: 'numeric', month: 'long', year: 'numeric' })}</dd></div>
    <div><dt>Registered / capacity</dt><dd>${event.registered} / ${event.capacity}</dd></div></dl>`,
    action('Close', 'close-dialog') +
    (managesEvents() ? link('Attendance', eventFilter('attendance', id), 'attendance') : '') +
    (canRegister(event, state.data.now) && !registered ? link('Register', addRoute('registrations', { selectedEvent: id }), undefined, true) : ''));
}

function attendanceOptions(registration) {
  const { attendance, feedback } = registration;
  return {
    title: attendance ? 'Edit attendance' : 'Record attendance',
    intro: `${registration.studentName} · ${findEvent(registration.clubEventId).title}`,
    fields: field('Attendance status', 'status', attendance?.status, {
      wide: true, values: feedback ? [['Present', 'Present']] : [['Present', 'Present'], ['Absent', 'Absent']]
    }),
    url: editUrl('attendance', registration.registrationId), method: attendance ? 'PUT' : 'POST', success: 'Attendance saved.'
  };
}

function feedbackOptions(registration) {
  const feedback = registration.feedback;
  return {
    title: feedback ? 'Edit feedback' : 'Rate event',
    intro: findEvent(registration.clubEventId).title,
    fields: field('Rating', 'rating', feedback?.rating, {
      wide: true, values: [1, 2, 3, 4, 5].map(rating => [rating, `${rating} ${rating === 1 ? 'star' : 'stars'}`])
    }) + field('Comment (optional)', 'comment', feedback?.comment, { type: 'textarea', max: 300, required: false, wide: true }),
    url: editUrl('feedback', registration.registrationId), method: feedback ? 'PUT' : 'POST', success: feedback ? 'Feedback updated.' : 'Feedback submitted.'
  };
}

function remove(path, id, title, help) {
  editForm({
    title, intro: help, url: editUrl(path, id), method: 'DELETE', remove: true,
    submit: path === 'feedback' ? 'Withdraw feedback' : 'Delete',
    success: path === 'feedback' ? 'Feedback withdrawn.' : 'Record deleted.'
  });
}

function deleteStudent(id) {
  if (state.data.registrations.some(registration => registration.studentId === id)) {
    notify('This student cannot be deleted because they have event registrations.', 'Unable to delete student');
    return;
  }
  remove('students', id, 'Delete student?', 'This will permanently delete the student.');
}

function deleteClub(id) {
  if (state.data.events.some(event => event.clubId === id)) {
    notify('This club cannot be deleted because it still has events.', 'Unable to delete club');
    return;
  }
  remove('clubs', id, 'Delete club?', 'This will permanently delete the club.');
}

function deleteEvent(id) {
  if (findEvent(id)?.registered > 0) {
    notify('This event cannot be deleted because students are already registered.', 'Unable to delete event');
    return;
  }
  remove('events', id, 'Delete event?', 'This will permanently delete the event.');
}

const handlers = {
  'close-dialog': () => dialog.close(),
  'demo-login': role => authenticate({
    role, email: { Admin: 'admin@clubtrack.example', ClubAdministrator: 'dr.tan@gmail.com', Student: 'student@clubtrack.example' }[role],
    password: 'ClubTrack2026!'
  }),
  logout: async () => {
    await api('/logout', 'POST');
    await startApp();
  },
  'delete-student': deleteStudent,
  'delete-club': deleteClub,
  'event-details': eventDetails,
  'registration-status': id => notify(alreadyRegistered(id), 'Already registered'),
  'delete-event': deleteEvent,
  'delete-registration': id => remove('registrations', id, 'Delete registration?', 'Attendance and feedback must be removed before deleting this registration.'),
  'edit-attendance': id => editForm(attendanceOptions(findRegistration(id))),
  'delete-attendance': id => remove('attendance', id, 'Delete attendance?', 'This will change the attendance status to Not Recorded.'),
  'edit-feedback': id => editForm(feedbackOptions(findRegistration(id))),
  'delete-feedback': id => remove('feedback', id, 'Withdraw feedback?', 'This removes your rating and comment from the event.')
};

document.addEventListener('submit', async event => {
  const form = event.target;
  if (form.id !== 'auth-form') return;
  event.preventDefault();
  const page = authPage();
  const creating = page === 'signup' || page === 'setup';
  form.querySelector('.error').hidden = true;
  if (creating && !validateFields(form)) return;
  const button = form.querySelector('button[type=submit]');
  const label = button.textContent;
  button.disabled = true;
  button.textContent = creating ? 'Creating account…' : 'Signing in…';
  try {
    const payload = getForm(form);
    if (page === 'signup') {
      await api('/signup', 'POST', payload);
      if (!form.isConnected) return;
      history.replaceState(null, '', '#login');
      render();
      root.querySelector('input[name=email]').value = payload.email.trim();
      root.querySelector('input[name=password]').focus();
      notify('Student account created. You can sign in now.');
    } else {
      await authenticate({ ...payload, role: page === 'admin' ? 'Admin' : payload.role }, page === 'setup');
    }
  } catch (error) {
    if (!creating || !showFieldErrors(form, error)) displayError(form, error);
    button.disabled = false;
    button.textContent = label;
  }
});
document.addEventListener('click', async event => {
  const button = event.target.closest('button[data-action]');
  if (!button) return;
  const handler = handlers[button.dataset.action];
  try {
    if (handler) await handler(button.dataset.id);
  } catch (error) {
    if (button.dataset.action === 'demo-login') displayError(root.querySelector('#auth-form'), error);
    else notify(error.message);
  }
});
document.addEventListener('input', event => {
  if (event.target.id !== 'student-search') return;
  const query = event.target.value.trim().toLowerCase();
  const rows = root.querySelectorAll('tbody tr');
  let count = 0;
  for (const row of rows) {
    const id = row.cells[0].textContent.toLowerCase();
    const name = row.cells[1].querySelector('strong').textContent.toLowerCase();
    row.hidden = !id.includes(query) && !name.includes(query);
    if (!row.hidden) count++;
  }
  document.querySelector('#student-count').textContent = `${count} student${count === 1 ? '' : 's'}`;
  document.querySelector('#no-students').hidden = !rows.length || count > 0;
});
document.addEventListener('change', event => {
  if (event.target.id !== 'event-filter') return;
  const { page } = route();
  location.hash = event.target.value ? eventFilter(page, event.target.value) : page;
});
document.addEventListener('invalid', event => {
  const input = event.target;
  if (!input.form?.matches('#auth-form, #record-form, #dialog-form')) return;
  event.preventDefault();
  if (notification.open) return;

  const label = input.closest('label')?.querySelector('span')?.textContent;
  notify(input.validationMessage, label ? 'Check ' + label.toLowerCase() : 'Check the form');
  notification.addEventListener('close', () => input.focus(), { once: true });
}, true);
window.addEventListener('hashchange', () => {
  if (!state.session || (state.session.user && !state.data) || location.hash === '#main-content') return;
  if (dialog.open) dialog.close();
  render();
  window.scrollTo(0, 0);
  document.querySelector('#main-content')?.focus({ preventScroll: true });
});
startApp().catch(error => {
  root.innerHTML = `<main id="main-content" class="loading"><div class="form">
    <h1>ClubTrack</h1><p class="error" role="alert">${escape(error.message)}</p><p>Check that the configured database is available, then reload the page.</p></div></main>`;
});
