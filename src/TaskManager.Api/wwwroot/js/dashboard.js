const elements = {
  form: document.getElementById('createTaskForm'),
  titleInput: document.getElementById('title'),
  descInput: document.getElementById('desc'),
  taskList: document.getElementById('taskList'),
  healthOut: document.getElementById('healthOut'),
  checkHealthBtn: document.getElementById('checkHealthBtn'),
  loadBalanceBtn: document.getElementById('loadBalanceBtn'),
  refreshTasksBtn: document.getElementById('refreshTasksBtn'),
  simulateFailureBtn: document.getElementById('simulateFailureBtn')
};

function showHealthOutput(text) {
  elements.healthOut.hidden = false;
  elements.healthOut.textContent = text;
}

function createTaskListItem(task) {
  const item = document.createElement('li');

  const details = document.createElement('div');
  const title = document.createElement('strong');
  title.textContent = task.title;
  details.appendChild(title);

  if (task.description) {
    const desc = document.createElement('div');
    desc.className = 'muted';
    desc.textContent = task.description;
    details.appendChild(desc);
  }

  const idLine = document.createElement('div');
  idLine.className = 'muted';
  idLine.textContent = `ID: ${task.id}`;
  details.appendChild(idLine);

  const deleteBtn = document.createElement('button');
  deleteBtn.type = 'button';
  deleteBtn.className = 'danger';
  deleteBtn.textContent = 'Delete';
  deleteBtn.addEventListener('click', () => deleteTask(task.id));

  item.append(details, deleteBtn);
  return item;
}

async function loadTasks() {
  const response = await fetch('/tasks', { cache: 'no-store' });
  const tasks = await response.json();

  elements.taskList.replaceChildren();
  if (!tasks.length) {
    const empty = document.createElement('li');
    empty.className = 'muted';
    empty.textContent = 'No tasks yet.';
    elements.taskList.appendChild(empty);
    return;
  }

  const items = tasks.map(createTaskListItem);
  elements.taskList.append(...items);
}

async function createTask(event) {
  event.preventDefault();

  const title = elements.titleInput.value;
  const description = elements.descInput.value;

  const response = await fetch('/tasks', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ title, description: description || null })
  });

  if (!response.ok) {
    alert(`Failed to create task: ${await response.text()}`);
    return;
  }

  elements.titleInput.value = '';
  elements.descInput.value = '';
  await loadTasks();
}

async function deleteTask(id) {
  await fetch(`/tasks/${id}`, { method: 'DELETE' });
  await loadTasks();
}

async function checkHealth() {
  const response = await fetch('/health', { cache: 'no-store' });
  const data = await response.json();
  showHealthOutput(`HTTP ${response.status}\n${JSON.stringify(data, null, 2)}`);
}

async function testLoadBalance() {
  showHealthOutput('Sending 8 concurrent /health requests...');

  const results = await Promise.all(
    Array.from({ length: 8 }, async (_, index) => {
      const response = await fetch(`/health?req=${index}&t=${Date.now()}`, { cache: 'no-store' });
      const data = await response.json();
      return `#${index + 1}: HTTP ${response.status} -> pod=${data.podName} image=${data.imageVersion} tasks=${data.taskCount}`;
    })
  );

  const tip = 'Tip: Browsers reuse HTTP keep-alive connections; run scripts/k8s-lab.ps1 -Step loadbalance to force fresh TCP connections per request.';
  showHealthOutput(`${results.join('\n')}\n\n${tip}`);
}

async function simulateFailure() {
  const response = await fetch('/health/simulate-failure', { method: 'POST' });
  const data = await response.json();
  showHealthOutput(JSON.stringify(data, null, 2));
}

elements.form.addEventListener('submit', createTask);
elements.checkHealthBtn.addEventListener('click', checkHealth);
elements.loadBalanceBtn.addEventListener('click', testLoadBalance);
elements.refreshTasksBtn.addEventListener('click', loadTasks);
elements.simulateFailureBtn.addEventListener('click', simulateFailure);

loadTasks();
