export const escape = value => String(value ?? '').replace(/[&<>"']/g, char => ({
  '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;'
})[char]);

const symbols = { overview: '⌂', students: '♙', clubs: '⚑', events: '▣', registrations: '▤', attendance: '☑', feedback: '☆', report: '▥', profile: '◎', plus: '+', pin: '♧', clock: '◷' };
export const icon = name => `<span class="icon" aria-hidden="true">${symbols[name] ?? ''}</span>`;
export const brand = () => `<a class="brand" href="#overview"><span class="brand-mark">${icon('registrations')}</span><span>Club<em>Track</em></span></a>`;
export const label = { overview: 'Overview', students: 'Students', clubs: 'Clubs', events: 'Events', registrations: 'Registrations', attendance: 'Attendance', feedback: 'Feedback', report: 'Event report', profile: 'My profile' };
export const date = (value, format = { weekday: 'short', day: 'numeric', month: 'short' }) => {
  if (!value) return '—';
  return new Intl.DateTimeFormat('en-GB', { ...format, timeZone: 'UTC' }).format(new Date(value.slice(0, 10) + 'T00:00:00Z'));
};
export const clock = value => value?.slice(0, 5) || '—';
export const start = event => `${event.eventDate}T${event.startTime.slice(0, 8)}`;
export const end = event => `${event.endDate}T${event.endTime.slice(0, 8)}`;
export const when = event => event.eventDate === event.endDate
  ? `${date(event.eventDate)}, ${clock(event.startTime)}–${clock(event.endTime)}`
  : `${date(event.eventDate)}, ${clock(event.startTime)} – ${date(event.endDate)}, ${clock(event.endTime)}`;

export function status(event, now) {
  const left = Math.max(0, event.capacity - event.registered);
  if (end(event) <= now) return ['Ended', ''];
  if (start(event) <= now) return ['In progress', 'low'];
  if (event.registrationDeadline < now.slice(0, 10)) return ['Closed', ''];
  if (!left) return ['Full', 'full'];
  return left <= 5 ? [`${left} left`, 'low'] : ['Open', 'open'];
}

export const canRegister = (event, now) => ['low', 'open'].includes(status(event, now)[1]) && start(event) > now;
export const hasRegistration = (data, id) => data.registrations.some(item => item.clubEventId === id);
export const badge = (text, tone = '') => `<span class="badge ${tone}">${escape(text)}</span>`;
export const meter = (taken, total) => `<span class="meter ${taken >= total ? 'full' : ''}" role="progressbar"
  aria-label="Reserved places" aria-valuemin="0" aria-valuemax="${total}" aria-valuenow="${taken}"><span style="width:${Math.round(taken * 100 / total)}%"></span></span>`;
export const empty = text => `<p class="empty">${escape(text)}</p>`;
export const action = (title, name, id = '', options = {}) =>
  `<button type="button" class="${options.style || 'button'}" data-action="${name}" data-id="${escape(id)}">${options.icon ? icon(options.icon) : ''}${escape(title)}</button>`;
export const link = (title, route, iconName, primary = false) =>
  `<a class="button ${primary ? 'primary' : ''}" href="#${escape(route)}">${iconName ? icon(iconName) : ''}${escape(title)}</a>`;
export const eventLink = event => action(event.title, 'event-details', event.clubEventId, { style: 'text-link' });
export const eventFilter = (page, id) => `${page}?event=${encodeURIComponent(id)}`;
export function addRoute(page, context = {}) {
  const params = new URLSearchParams(Object.entries(context).filter(([, value]) => value));
  return `${page}/add${params.size ? '?' + params : ''}`;
}
const heading = (title, kicker, actions = '') => `<div class="page-head">
  <div>${kicker ? `<p class="eyebrow">${escape(kicker)}</p>` : ''}<h1>${escape(title)}</h1></div>
  ${actions && `<div class="actions">${actions}</div>`}</div>`;
const panelHeader = (title, trailing = '') => `<div class="panel-head"><h2>${escape(title)}</h2>${trailing}</div>`;
const table = (headings, rows, emptyText) => rows.length ? `<div class="table-scroll" tabindex="0" role="region" aria-label="Results"><table>
  <thead><tr>${headings.map(name => `<th scope="col">${escape(name)}</th>`).join('')}</tr></thead>
  <tbody>${rows.map(cells => `<tr>${cells.map(cell => `<td>${cell}</td>`).join('')}</tr>`).join('')}</tbody></table></div>` : empty(emptyText);
const inline = (title, name, id, remove = false) => action(title, name, id, { style: `text-link${remove ? ' remove' : ''}` });
const inlineLink = (title, route) => `<a class="text-link" href="#${escape(route)}">${escape(title)}</a>`;
const inlineAdd = (title, page, context) => inlineLink(title, addRoute(page, context));
const inlineEdit = (page, id, context = {}) => {
  const params = new URLSearchParams({ id, ...context });
  return inlineLink('Edit', `${page}/edit?${params}`);
};
const controls = (...items) => `<div class="table-actions">${items.join('')}</div>`;
const sub = (text, extra = '') => `<strong>${escape(text)}</strong>${extra && `<small>${escape(extra)}</small>`}`;
const idText = value => `<span class="mono">${escape(value)}</span>`;
const attendanceBadge = value => value ? badge(value.status, value.status === 'Present' ? 'open' : 'full') : badge('Not Recorded', 'pending');
const rateText = feedback => feedback ? `<strong>${feedback.rating} / 5</strong>` : badge('Not Rated', 'pending');
const clockRange = event => `<span class="mono when">${escape(when(event))}</span>`;

export function counts(data, admin, systemAdmin = admin) {
  return {
    ...(systemAdmin ? { students: data.students.length } : {}), clubs: data.clubs.length, events: data.events.length,
    registrations: data.registrations.length, ...(admin ? { attendance: data.registrations.filter(item => item.attendance).length } : {}),
    feedback: data.registrations.filter(item => item.feedback).length
  };
}

export function shell(view, data, user, demo, form) {
  const { page } = view;
  const systemAdmin = user.role === 'Admin';
  const clubAdmin = user.role === 'ClubAdministrator';
  const admin = systemAdmin || clubAdmin;
  const totals = counts(data, admin, systemAdmin);
  const menu = [
    ['', ['overview']],
    ['Directory', systemAdmin ? ['students', 'clubs'] : clubAdmin ? ['clubs'] : ['clubs', 'profile']],
    ['Events', ['events', 'registrations']],
    ['On the day', admin ? ['attendance', 'feedback', 'report'] : ['feedback']]
  ];
  const nav = menu.map(([section, links]) => `${section ? `<p class="nav-label">${section}</p>` : ''}${links.map(name =>
    `<a class="nav-link" href="#${name}"${page === name ? ' aria-current="page"' : ''}>${icon(name)}${label[name]}${name in totals ? `<small>${totals[name]}</small>` : ''}</a>`
  ).join('')}`).join('');
  const today = date(data.now, { weekday: 'short', day: 'numeric', month: 'short', year: 'numeric' });
  const breadcrumb = form
    ? `<nav class="breadcrumb" aria-label="Breadcrumb">
        <a href="#${escape(form.returnRoute)}">${label[page]}</a>
        <span aria-hidden="true">&gt;</span><span aria-current="page">${escape(form.title)}</span>
      </nav>`
    : `<span>${label[page]}</span>`;
  return `<div class="app">
    <aside class="sidebar">${brand()}<nav aria-label="Main navigation">${nav}</nav>
      <footer class="side-footer"><div>${demo ? 'Local demo · fictional data' : escape(user.name)}<br>Times shown in MYT (UTC+8)</div></footer>
    </aside>
    <div class="work"><header class="topbar">
      ${breadcrumb}<div class="top-meta"><time>${today}</time><span class="pill">${demo ? 'Local demo' : clubAdmin ? 'Club Administrator' : escape(user.role)}</span>
      ${action('Sign out', 'logout', '', { style: 'signout' })}</div>
    </header><main class="content" id="main-content" tabindex="-1">${form ? formPage(form) : screens[page](view, data, admin, systemAdmin)}</main></div>
  </div>`;
}

function eventTable(events, data, admin, compact = false, clubId) {
  const rows = events.map(event => {
    const registered = !admin && hasRegistration(data, event.clubEventId);
    const signup = registered ? inline('Registered', 'registration-status', event.clubEventId)
      : canRegister(event, data.now) ? inlineAdd('Register', 'registrations', { selectedEvent: event.clubEventId }) : '';
    return [
      `${eventLink(event)}<small>${escape(event.clubName)}</small>`,
      clockRange(event), escape(event.venue),
      `<div class="places">${idText(`${event.registered}/${event.capacity}`)}${meter(event.registered, event.capacity)}</div>`,
      compact && registered ? badge('Registered', 'open') : badge(...status(event, data.now)),
      ...(!compact ? [controls(
        signup,
        admin ? inlineEdit('events', event.clubEventId, clubId ? { club: clubId } : {}) : '',
        admin ? inline('Delete', 'delete-event', event.clubEventId, true) : ''
      )] : [])
    ];
  });
  return table(['Event', 'When', 'Venue', 'Places', 'Status', ...(!compact ? ['Actions'] : [])], rows, 'No events to display.');
}

function ticket(event, data, admin) {
  const dots = Math.min(40, event.capacity);
  const reserved = Math.round(dots * event.registered / event.capacity);
  return `<article class="ticket panel">
    <div class="ticket-date"><span>${date(event.eventDate, { month: 'short' })}</span>
      <strong>${Number(event.eventDate.slice(8, 10))}</strong><span>${date(event.eventDate, { weekday: 'short' })}</span></div>
    <div class="ticket-info"><h3>${eventLink(event)}</h3><p>${escape(event.clubName)}</p>
      <div class="ticket-meta"><span>${icon('pin')} ${escape(event.venue)}</span>
      <span>${icon('clock')} ${clock(event.startTime)}–${clock(event.endTime)}</span></div>
      <div class="seats" aria-hidden="true">${Array.from({ length: dots }, (_, index) => index < reserved ? '<span class="taken"></span>' : '<span></span>').join('')}</div>
    </div>
    <div class="ticket-actions">${badge(...status(event, data.now))}<strong>${event.registered} / ${event.capacity} places</strong>
      ${meter(event.registered, event.capacity)}
      ${!admin && hasRegistration(data, event.clubEventId) ? action('Registered', 'registration-status', event.clubEventId, { style: 'button small' })
        : canRegister(event, data.now) ? `<a class="button primary small" href="#${escape(addRoute('registrations', { selectedEvent: event.clubEventId }))}">${icon('plus')} Register</a>` : ''}
      ${admin ? `<a class="button small" href="#${eventFilter('attendance', event.clubEventId)}">${icon('attendance')} Check-in</a>` : ''}
    </div></article>`;
}

function attention(upcoming, data, admin) {
  const full = upcoming.filter(event => status(event, data.now)[1] === 'full')
    .map(event => ({ event, tag: ['Full', 'full'], summary: `All ${event.capacity} places taken. Registration is full.` }));
  const low = upcoming.filter(event => status(event, data.now)[1] === 'low')
    .map(event => ({ event, tag: status(event, data.now), summary: `${event.registered} of ${event.capacity} places taken.` }));
  const unrecorded = new Map();
  if (admin) {
    for (const registration of data.registrations) {
      if (!registration.attendance) unrecorded.set(registration.clubEventId, (unrecorded.get(registration.clubEventId) ?? 0) + 1);
    }
  }
  const missing = data.events.filter(event => start(event) <= data.now && unrecorded.has(event.clubEventId))
    .map(event => ({
      event, tag: ['Not Recorded', 'pending'],
      summary: `${unrecorded.get(event.clubEventId)} participant(s) still need an attendance record.`,
      link: `<a href="#${eventFilter('attendance', event.clubEventId)}">Record now</a>`
    }));
  const items = [...full.slice(0, 1), ...low.slice(0, 1), ...missing.slice(0, 1)];
  return `<section class="panel">${panelHeader('Needs attention', `<span>${full.length + low.length + missing.length}</span>`)}
    ${items.length ? items.map(item => `<div class="attention-row">${badge(...item.tag)}
      <div><strong>${eventLink(item.event)}</strong><p>${escape(item.summary)}</p>${item.link ?? ''}</div></div>`).join('') : empty('You’re all caught up.')}</section>`;
}

function overview(_view, data, admin, systemAdmin) {
  const totals = Object.entries(counts(data, admin, systemAdmin));
  const upcoming = data.events.filter(event => start(event) > data.now);
  const [next] = upcoming;
  const days = next ? Math.round((Date.parse(next.eventDate) - Date.parse(data.now.slice(0, 10))) / 86400000) : 0;
  const actions = (admin ? link('New event', addRoute('events'), 'plus') : '') +
    link(admin ? 'Register a student' : 'Register for an event', addRoute('registrations'), 'registrations', true);
  const dateLabel = date(data.now, { weekday: 'long', day: 'numeric', month: 'long', year: 'numeric' });
  return `${heading('Overview', dateLabel, actions)}
    <section class="metrics" aria-label="ClubTrack totals" style="--metric-columns:${totals.length}">${totals.map(([name, count]) =>
      `<a class="metric" href="#${name}"><span>${icon(name)} ${label[name]}</span><strong>${count}</strong></a>`).join('')}</section>
    <div class="overview-grid"><section class="next-event">
      <p class="eyebrow">${next ? (days ? `Next up · in ${days} ${days === 1 ? 'day' : 'days'}` : 'Next up · today') : 'Next up'}</p>
      ${next ? ticket(next, data, admin) : `<div class="panel">${empty('Upcoming events will appear here.')}</div>`}
    </section>${attention(upcoming, data, admin)}</div>
    <section class="panel">${panelHeader('Upcoming events', '<a href="#events">All events</a>')}
      ${eventTable(upcoming.slice(0, 6), data, admin, true)}</section>`;
}

function students(_view, data) {
  const rows = data.students.map(student => [
    idText(student.studentId), sub(student.studentName, student.programme), escape(student.email), escape(student.phoneNum),
    controls(inlineLink('Edit', `students/edit?student=${encodeURIComponent(student.studentId)}`),
      inline('Delete', 'delete-student', student.studentId, true))
  ]);
  return `${heading('Students', 'Directory', link('Add student', addRoute('students'), 'plus', true))}
    <section class="panel">
    <div class="toolbar"><label>Search students<input id="student-search" type="search" placeholder="Name or student number"></label><p class="count" id="student-count">${rows.length} students</p></div>
    ${table(['Student number', 'Full name', 'Email', 'Phone', 'Actions'], rows, 'No students yet.')}
    <p class="empty" id="no-students" hidden>No students match your search.</p></section>`;
}

function clubs(_view, data, admin, systemAdmin) {
  const cards = data.clubs.map(club => {
    const events = data.events.filter(event => event.clubId === club.clubId);
    return `<article class="panel club-card"><div><h2>${escape(club.clubName)}</h2><small class="muted">Club ID · ${idText(club.clubId)}<br>Advisor · ${escape(club.superAdvisor)}</small></div>
      ${club.email ? `<p class="muted">Login email · ${idText(club.email)}</p>` : ''}
      <p class="muted">${escape(club.description)}</p>
      ${events.length ? `<ul>${events.slice(0, 4).map(event => `<li>${eventLink(event)} <small class="muted">· ${date(event.eventDate)}</small></li>`).join('')}</ul>` : '<p class="muted">No events yet.</p>'}
      <div class="actions">${events.length ? link(`View ${events.length} ${events.length === 1 ? 'event' : 'events'}`, `events?club=${encodeURIComponent(club.clubId)}`) : ''}
      ${admin ? link('Edit', `clubs/edit?id=${encodeURIComponent(club.clubId)}`) : ''}
      ${systemAdmin ? action('Delete', 'delete-club', club.clubId, { style: 'button danger' }) : ''}</div>
    </article>`;
  });
  return `${heading('Clubs', 'Directory', systemAdmin ? link('Add club', addRoute('clubs'), 'plus', true) : '')}
    ${cards.length ? `<div class="club-list">${cards.join('')}</div>` : `<section class="panel">${empty('No clubs yet.')}</section>`}`;
}

function events(view, data, admin) {
  const selected = view.params.get('club');
  const club = data.clubs.find(club => club.clubId === selected);
  const shown = club ? data.events.filter(event => event.clubId === selected) : data.events;
  return `${heading('Events', club?.clubName || '', admin ? link('New event', addRoute('events', { club: club?.clubId }), 'plus', true) : '')}
    <section class="panel">${club ? panelHeader(club.clubName, '<a href="#events">Clear club filter</a>') : ''}
    ${eventTable(shown, data, admin, false, club?.clubId)}</section>`;
}

function formPage(form) {
  const { title, fields, intro, message, submit = 'Save', returnRoute } = form;
  if (message) return `${heading(title)}<section class="panel add-form-panel">
    <div class="add-form-fields"><p>${escape(message)}</p>
      <div class="actions">${link('Back to list', returnRoute)}${form.nextLink ?? ''}</div>
    </div>
  </section>`;
  return `${heading(title)}
    <form id="record-form" class="panel add-form-panel">
      <div class="add-form-fields">
        ${intro ? `<p class="muted">${escape(intro)}</p>` : ''}
        <div class="form-grid">${fields}</div>
        <p class="error" role="alert" tabindex="-1" hidden></p>
      </div>
      <div class="add-form-actions">
        ${link('Cancel', returnRoute)}
        <button type="submit" class="button primary">${escape(submit)}</button>
      </div>
    </form>`;
}

function eventFilterBar(view, data) {
  const active = view.params.get('event') || '';
  return `<div class="toolbar"><label>Filter by event<select id="event-filter"><option value="">All events</option>
    ${data.events.map(event => `<option value="${escape(event.clubEventId)}" ${event.clubEventId === active ? 'selected' : ''}>${escape(event.title)} · ${date(event.eventDate)}</option>`).join('')}</select></label></div>`;
}
const filtered = (view, data) => {
  const id = view.params.get('event');
  return id ? data.registrations.filter(registration => registration.clubEventId === id) : data.registrations;
};

function registrations(view, data, admin) {
  const eventId = view.params.get('event');
  const rows = filtered(view, data).map(registration => {
    const event = data.events.find(event => event.clubEventId === registration.clubEventId);
    const eventInfo = `${eventLink(event)}<small>${escape(when(event))}</small>`;
    const locked = registration.attendance || registration.feedback;
    return [
      idText(registration.registrationId), ...(admin ? [sub(registration.studentName, registration.studentId)] : []),
      eventInfo, date(registration.registeredAt), badge('Registered', 'open'),
      ...(admin ? [controls(locked ? '' : inlineEdit('registrations', registration.registrationId, eventId ? { event: eventId } : {}),
        inline('Delete', 'delete-registration', registration.registrationId, true))] : [])
    ];
  });
  return `${heading(admin ? 'Registrations' : 'My registrations', '', link(admin ? 'Register a student' : 'Register for an event',
    addRoute('registrations', { event: eventId }), 'plus', true))}
    <section class="panel">${eventFilterBar(view, data)}
    ${table(['Registration', ...(admin ? ['Student'] : []), 'Event', 'Registered on', 'Status', ...(admin ? ['Actions'] : [])], rows,
      'No registrations for this selection.')}</section>`;
}

function attendance(view, data) {
  const rows = filtered(view, data).map(registration => {
    const event = data.events.find(event => event.clubEventId === registration.clubEventId);
    return [
      sub(registration.studentName, registration.studentId), `${eventLink(event)}<small>${escape(when(event))}</small>`,
      attendanceBadge(registration.attendance), registration.attendance ? date(registration.attendance.recordedAt) : '—',
      controls(
        registration.attendance ? inline('Edit', 'edit-attendance', registration.registrationId)
          : start(event) <= data.now ? inlineAdd('Record', 'attendance', { registration: registration.registrationId, event: view.params.get('event') })
          : '<small class="muted">Opens at event start</small>',
        registration.attendance && !registration.feedback ? inline('Delete', 'delete-attendance', registration.registrationId, true) : ''
      )
    ];
  });
  return `${heading('Attendance', 'On the day')}<section class="panel">${eventFilterBar(view, data)}
    ${table(['Student', 'Event', 'Status', 'Recorded on', 'Actions'], rows, 'No registered participants for this selection.')}</section>`;
}

function feedback(view, data, admin) {
  const rows = filtered(view, data).map(registration => {
    const event = data.events.find(event => event.clubEventId === registration.clubEventId);
    const entry = registration.feedback;
    let actions = '';
    if (!admin) {
      if (entry) actions = controls(inline('Edit', 'edit-feedback', registration.registrationId),
        inline('Withdraw', 'delete-feedback', registration.registrationId, true));
      else if (registration.attendance?.status === 'Present' && end(event) <= data.now)
        actions = controls(inlineAdd('Rate event', 'feedback', { registration: registration.registrationId, event: view.params.get('event') }));
    }
    return [...(admin ? [sub(registration.studentName, registration.studentId)] : []),
      `${eventLink(event)}<small>${escape(when(event))}</small>`, rateText(entry), escape(entry?.comment ?? '—'),
      ...(admin ? [] : [actions])
    ];
  });
  return `${heading(admin ? 'Feedback' : 'My feedback', 'On the day')}
    <section class="panel">${eventFilterBar(view, data)}
    ${table([...(admin ? ['Student'] : []), 'Event', 'Rating', 'Comment', ...(admin ? [] : ['Actions'])], rows, 'No registrations for this selection.')}</section>`;
}

function report(_view, data) {
  const groups = Map.groupBy(data.registrations, registration => registration.clubEventId);
  const rows = data.events.map(event => {
    const roster = groups.get(event.clubEventId) ?? [];
    const present = roster.filter(registration => registration.attendance?.status === 'Present').length;
    const absent = roster.filter(registration => registration.attendance?.status === 'Absent').length;
    const ratings = roster.flatMap(registration => registration.feedback ? [registration.feedback.rating] : []);
    const average = ratings.length ? ratings.reduce((total, rating) => total + rating, 0) / ratings.length : null;
    return [
      `${eventLink(event)}<small>${escape(event.clubName)} · ${date(event.eventDate)}</small>`, roster.length, present, absent,
      roster.length - present - absent,
      roster.length ? `<strong>${(100 * present / roster.length).toFixed(1)}%</strong>` : '—',
      average === null ? badge('Not Rated', 'pending') : `<strong>${average.toFixed(2)} / 5</strong><small>${ratings.length} rating(s)</small>`
    ];
  });
  return `${heading('Event report', 'On the day')}<section class="panel">
    ${panelHeader('Event performance')}
    ${table(['Event', 'Registered', 'Present', 'Absent', 'Not recorded', 'Attendance rate', 'Average rating'], rows, 'Add an event to view its performance.')}
    ${rows.length ? '<p class="empty">Attendance rate is the share of registered students marked Present. The average rating uses submitted feedback.</p>' : ''}</section>`;
}

function profile(_view, data) {
  const [student] = data.students;
  if (!student) return empty('Your profile is unavailable.');
  return `${heading('My profile', 'Directory', link('Edit profile', 'profile/edit', undefined, true))}
    <section class="panel club-card"><h2>${escape(student.studentName)}</h2>
    <dl class="detail-list"><div><dt>Student number</dt><dd>${idText(student.studentId)}</dd></div>
    <div><dt>Programme</dt><dd>${escape(student.programme)}</dd></div>
    <div><dt>Login email</dt><dd>${escape(student.email)}</dd></div>
    <div><dt>Phone</dt><dd>${escape(student.phoneNum)}</dd></div></dl></section>`;
}

const screens = { overview, students, clubs, events, registrations, attendance, feedback, report, profile };
