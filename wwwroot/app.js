// =================================================================
// CQRS & MEDIATR STUDIO - JAVASCRIPT CLIENT (wwwroot/app.js)
// =================================================================

const API_BASE = '/api';

// State của ứng dụng Web Client
const state = {
  products: [],
  totalCount: 0,
  pageNumber: 1,
  pageSize: 5,
  totalPages: 1,
  searchTerm: '',
  editingProductId: null,
  activeLogFilter: 'All',
  logPollingInterval: null,
  theme: localStorage.getItem('cqrs_theme') || 'dark'
};

// =================================================================
// 1. KHỞI TẠO ỨNG DỤNG
// =================================================================
document.addEventListener('DOMContentLoaded', () => {
  initTheme();
  setupEventListeners();
  loadProducts();
  loadActivities();

  // Polling nhẹ để cập nhật Live Activity Logs định kỳ 2.5s
  state.logPollingInterval = setInterval(loadActivities, 2500);
});

// =================================================================
// 2. THEME & GIAO DIỆN SÁNG / TỐI
// =================================================================
function initTheme() {
  document.documentElement.setAttribute('data-theme', state.theme);
  updateThemeIcons();
}

function toggleTheme() {
  state.theme = state.theme === 'dark' ? 'light' : 'dark';
  document.documentElement.setAttribute('data-theme', state.theme);
  localStorage.setItem('cqrs_theme', state.theme);
  updateThemeIcons();
}

function updateThemeIcons() {
  const sunIcon = document.getElementById('themeIconSun');
  const moonIcon = document.getElementById('themeIconMoon');
  if (state.theme === 'dark') {
    sunIcon.classList.remove('hidden');
    moonIcon.classList.add('hidden');
  } else {
    sunIcon.classList.add('hidden');
    moonIcon.classList.remove('hidden');
  }
}

// =================================================================
// 3. THIẾT LẬP SỰ KIỆN TƯƠNG TÁC
// =================================================================
function setupEventListeners() {
  // Theme toggle
  document.getElementById('themeToggleBtn').addEventListener('click', toggleTheme);

  // Form Submit (Create or Update Command)
  document.getElementById('productForm').addEventListener('submit', handleFormSubmit);

  // Quick Test Sample Data
  document.getElementById('btnQuickTest').addEventListener('click', fillRandomSample);

  // Reset form
  document.getElementById('btnResetForm').addEventListener('click', resetForm);
  document.getElementById('btnCancelEdit').addEventListener('click', resetForm);

  // Refresh table button
  document.getElementById('btnRefreshList').addEventListener('click', () => loadProducts(state.pageNumber, state.searchTerm));

  // Search input debounced
  const searchInput = document.getElementById('searchInput');
  const btnClearSearch = document.getElementById('btnClearSearch');

  let debounceTimer;
  searchInput.addEventListener('input', (e) => {
    const val = e.target.value;
    btnClearSearch.classList.toggle('hidden', !val);
    clearTimeout(debounceTimer);
    debounceTimer = setTimeout(() => {
      state.searchTerm = val;
      state.pageNumber = 1;
      loadProducts();
    }, 350);
  });

  btnClearSearch.addEventListener('click', () => {
    searchInput.value = '';
    btnClearSearch.classList.add('hidden');
    state.searchTerm = '';
    state.pageNumber = 1;
    loadProducts();
  });

  // Pagination buttons
  document.getElementById('btnPrevPage').addEventListener('click', () => {
    if (state.pageNumber > 1) {
      state.pageNumber--;
      loadProducts();
    }
  });

  document.getElementById('btnNextPage').addEventListener('click', () => {
    if (state.pageNumber < state.totalPages) {
      state.pageNumber++;
      loadProducts();
    }
  });

  // Activity Log Controls
  document.getElementById('btnClearLogs').addEventListener('click', handleClearLogs);

  // Log filter buttons
  document.querySelectorAll('.log-filter-btn').forEach(btn => {
    btn.addEventListener('click', (e) => {
      document.querySelectorAll('.log-filter-btn').forEach(b => b.classList.remove('active'));
      e.target.classList.add('active');
      state.activeLogFilter = e.target.getAttribute('data-filter');
      renderActivityLogs();
    });
  });
}

// =================================================================
// 4. CQRS QUERY: LẤY DANH SÁCH SẢN PHẨM (GetProductsQuery)
// =================================================================
async function loadProducts(page = state.pageNumber, search = state.searchTerm) {
  try {
    animatePipelineStep(['http', 'perf', 'val', 'handler', 'db']);
    const params = new URLSearchParams({
      pageNumber: page,
      pageSize: state.pageSize
    });
    if (search) params.append('searchTerm', search);

    const response = await fetch(`${API_BASE}/products?${params.toString()}`);
    if (!response.ok) throw new Error('Không thể tải danh sách sản phẩm');

    const data = await response.json();
    state.products = data.items || [];
    state.totalCount = data.totalCount || 0;
    state.pageNumber = data.pageNumber || 1;
    state.totalPages = data.totalPages || 1;

    renderProductsTable();
    updatePaginationControls();
    updateDashboardStats();
    loadActivities();
  } catch (err) {
    console.error('Lỗi truy vấn GetProductsQuery:', err);
    showToast('Lỗi tải danh sách sản phẩm: ' + err.message, 'error');
  }
}

function renderProductsTable() {
  const tbody = document.getElementById('productsTableBody');
  if (!state.products || state.products.length === 0) {
    tbody.innerHTML = `
      <tr>
        <td colspan="6" class="text-center" style="padding: 2rem; color: var(--text-muted);">
          Không tìm thấy sản phẩm nào phù hợp trong CSDL SQLite.
        </td>
      </tr>`;
    return;
  }

  tbody.innerHTML = state.products.map(p => {
    const isLow = p.stockQuantity <= 5;
    const formattedPrice = new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND' }).format(p.price);
    const createdDate = new Date(p.createdAt).toLocaleDateString('vi-VN', {
      hour: '2-digit', minute: '2-digit', day: '2-digit', month: '2-digit', year: 'numeric'
    });

    return `
      <tr id="row-${p.id}">
        <td><span class="sku-badge">${escapeHtml(p.sku)}</span></td>
        <td><strong>${escapeHtml(p.name)}</strong></td>
        <td class="text-right" style="font-weight: 600; color: #818CF8;">${formattedPrice}</td>
        <td class="text-center">
          <span class="stock-chip ${isLow ? 'stock-low' : 'stock-ok'}">
            ${p.stockQuantity} ${isLow ? '⚠️ Thấp' : 'đơn vị'}
          </span>
        </td>
        <td style="font-size: 0.72rem; color: var(--text-dim);">${createdDate}</td>
        <td class="text-center">
          <div class="action-buttons">
            <button class="btn-action-edit" onclick="startEditProduct('${p.id}')" title="Sửa sản phẩm">
              ✏️ Sửa
            </button>
            <button class="btn-action-del" onclick="handleDeleteProduct('${p.id}', '${escapeHtml(p.name)}')" title="Xóa sản phẩm">
              🗑️ Xóa
            </button>
          </div>
        </td>
      </tr>
    `;
  }).join('');
}

function updatePaginationControls() {
  const info = document.getElementById('paginationInfo');
  const prevBtn = document.getElementById('btnPrevPage');
  const nextBtn = document.getElementById('btnNextPage');
  const badge = document.getElementById('currentPageBadge');

  info.textContent = `Tổng: ${state.totalCount} sản phẩm (Trang ${state.pageNumber}/${state.totalPages || 1})`;
  badge.textContent = `Trang ${state.pageNumber}/${state.totalPages || 1}`;

  prevBtn.disabled = state.pageNumber <= 1;
  nextBtn.disabled = state.pageNumber >= state.totalPages;
}

function updateDashboardStats() {
  const totalCountEl = document.getElementById('statTotalCount');
  const totalValEl = document.getElementById('statTotalValue');
  const lowStockEl = document.getElementById('statLowStock');

  totalCountEl.textContent = state.totalCount;

  // Tính sơ bộ tổng giá trị tồn kho từ các sản phẩm hiện có
  const totalVal = state.products.reduce((sum, p) => sum + (p.price * p.stockQuantity), 0);
  totalValEl.textContent = new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND' }).format(totalVal);

  const lowCount = state.products.filter(p => p.stockQuantity <= 5).length;
  lowStockEl.textContent = lowCount;
}

// =================================================================
// 5. CQRS COMMAND: TẠO MỚI HOẶC SỬA SẢN PHẨM
// =================================================================
async function handleFormSubmit(e) {
  e.preventDefault();
  clearValidationErrors();

  const name = document.getElementById('productName').value.trim();
  const sku = document.getElementById('productSku').value.trim();
  const price = parseFloat(document.getElementById('productPrice').value);
  const stockQuantity = parseInt(document.getElementById('productStock').value, 10);

  const submitBtn = document.getElementById('btnSubmit');
  const spinner = document.getElementById('submitSpinner');
  const btnText = document.getElementById('btnSubmitText');

  submitBtn.disabled = true;
  spinner.classList.remove('hidden');

  try {
    if (state.editingProductId) {
      // Gửi UpdateProductCommand
      animatePipelineStep(['http', 'perf', 'val', 'handler', 'db']);
      const command = {
        id: state.editingProductId,
        name,
        sku,
        price,
        stockQuantity
      };

      const res = await fetch(`${API_BASE}/products/${state.editingProductId}`, {
        method: 'PUT',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(command)
      });

      const resData = await res.json();
      if (!res.ok) {
        handleApiErrors(resData);
        highlightPipelineFailure('val');
        return;
      }

      showToast('Cập nhật sản phẩm thành công!', 'success');
      resetForm();
      await loadProducts();
    } else {
      // Gửi CreateProductCommand (Sẽ kích hoạt Domain Event)
      animatePipelineStep(['http', 'perf', 'val', 'handler', 'db', 'event']);
      const command = {
        name,
        sku,
        price,
        stockQuantity
      };

      const res = await fetch(`${API_BASE}/products`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(command)
      });

      const resData = await res.json();
      if (!res.ok) {
        handleApiErrors(resData);
        highlightPipelineFailure('val');
        return;
      }

      showToast(`Đã tạo sản phẩm '${name}' thành công!`, 'success');
      resetForm();
      await loadProducts();
    }
  } catch (err) {
    console.error('Lỗi khi gửi Command:', err);
    showToast('Lỗi hệ thống khi gửi Command: ' + err.message, 'error');
  } finally {
    submitBtn.disabled = false;
    spinner.classList.add('hidden');
    loadActivities();
  }
}

// Chuyển form sang chế độ Sửa sản phẩm
function startEditProduct(id) {
  const product = state.products.find(p => p.id === id);
  if (!product) return;

  state.editingProductId = product.id;
  document.getElementById('productId').value = product.id;
  document.getElementById('productName').value = product.name;
  document.getElementById('productSku').value = product.sku;
  document.getElementById('productPrice').value = product.price;
  document.getElementById('productStock').value = product.stockQuantity;

  document.getElementById('formTitle').textContent = `Sửa Sản Phẩm (UpdateProductCommand)`;
  document.getElementById('btnSubmitText').textContent = 'Gửi UpdateProductCommand';
  document.getElementById('btnCancelEdit').classList.remove('hidden');

  // Scroll nhẹ tới form
  document.getElementById('productForm').scrollIntoView({ behavior: 'smooth', block: 'center' });
}

// Reset form về trạng thái ban đầu
function resetForm() {
  state.editingProductId = null;
  document.getElementById('productId').value = '';
  document.getElementById('productForm').reset();
  clearValidationErrors();

  document.getElementById('formTitle').textContent = 'Tạo Sản Phẩm Mới (CreateProductCommand)';
  document.getElementById('btnSubmitText').textContent = 'Gửi CreateProductCommand';
  document.getElementById('btnCancelEdit').classList.add('hidden');
}

// Điền mẫu nhanh để test các kịch bản
function fillRandomSample() {
  const samples = [
    { name: 'Tai nghe Sony WH-1000XM5 Wireless', sku: 'PROD-SONY-' + Math.floor(100 + Math.random() * 900), price: 6990000, stock: 15 },
    { name: 'Chuột Logitech MX Anywhere 3S', sku: 'PROD-LOGI-' + Math.floor(100 + Math.random() * 900), price: 1850000, stock: 3 }, // Stock <= 5 để trigger cảnh báo
    { name: 'Màn hình LG UltraFine 27UP850 4K', sku: 'PROD-LG-' + Math.floor(100 + Math.random() * 900), price: 9200000, stock: 8 },
    { name: 'Cáp sạc Anker PowerLine III Flow 100W', sku: 'PROD-ANK-' + Math.floor(100 + Math.random() * 900), price: 350000, stock: 50 }
  ];

  const item = samples[Math.floor(Math.random() * samples.length)];
  document.getElementById('productName').value = item.name;
  document.getElementById('productSku').value = item.sku;
  document.getElementById('productPrice').value = item.price;
  document.getElementById('productStock').value = item.stock;
  clearValidationErrors();
}

// =================================================================
// 6. CQRS COMMAND: XÓA SẢN PHẨM (DeleteProductCommand)
// =================================================================
async function handleDeleteProduct(id, name) {
  if (!confirm(`Bạn có chắc chắn muốn xóa sản phẩm "${name}" khỏi SQLite CSDL không?`)) {
    return;
  }

  try {
    animatePipelineStep(['http', 'perf', 'handler', 'db']);
    const res = await fetch(`${API_BASE}/products/${id}`, {
      method: 'DELETE'
    });

    if (!res.ok) {
      const err = await res.json();
      throw new Error(err.message || 'Xóa thất bại.');
    }

    showToast(`Đã xóa sản phẩm "${name}" thành công!`, 'success');
    await loadProducts();
  } catch (err) {
    console.error('Lỗi DeleteProductCommand:', err);
    showToast('Lỗi khi xóa: ' + err.message, 'error');
  } finally {
    loadActivities();
  }
}

// =================================================================
// 7. LIVE CQRS ACTIVITY LOG & PIPELINE TRACER
// =================================================================
let activityLogsCache = [];

async function loadActivities() {
  try {
    const res = await fetch(`${API_BASE}/activities?count=50`);
    if (!res.ok) return;
    activityLogsCache = await res.json();
    renderActivityLogs();
  } catch (e) {
    // Polling error silent
  }
}

function renderActivityLogs() {
  const container = document.getElementById('logStreamList');
  if (!activityLogsCache || activityLogsCache.length === 0) {
    container.innerHTML = `
      <div style="text-align: center; color: var(--text-dim); padding: 2rem; font-size: 0.8rem;">
        Chưa có hoạt động nào được ghi nhận. Thao tác trên Form hoặc Danh sách để xem Live Trace.
      </div>`;
    return;
  }

  let filtered = activityLogsCache;
  if (state.activeLogFilter !== 'All') {
    filtered = activityLogsCache.filter(l => l.category === state.activeLogFilter);
  }

  container.innerHTML = filtered.map(log => {
    const timeStr = new Date(log.timestamp).toLocaleTimeString('vi-VN', {
      hour: '2-digit', minute: '2-digit', second: '2-digit'
    });

    const elapsedBadge = log.elapsedMilliseconds !== null && log.elapsedMilliseconds !== undefined
      ? `<span class="elapsed-pill">⏱️ ${log.elapsedMilliseconds}ms</span>`
      : '';

    return `
      <div class="log-item status-${log.status}">
        <div class="log-item-header">
          <div class="log-title-area">
            <span class="log-cat-badge cat-${log.category}">${log.category}</span>
            <span>${escapeHtml(log.title)}</span>
          </div>
          <div class="log-meta">
            ${elapsedBadge}
            <span>${timeStr}</span>
          </div>
        </div>
        <div class="log-detail">${escapeHtml(log.detail)}</div>
      </div>
    `;
  }).join('');
}

async function handleClearLogs() {
  try {
    await fetch(`${API_BASE}/activities`, { method: 'DELETE' });
    activityLogsCache = [];
    renderActivityLogs();
    showToast('Đã xóa lịch sử log hoạt động', 'info');
  } catch (e) {
    showToast('Không thể xóa log', 'error');
  }
}

// =================================================================
// 8. PIPELINE STEPPER VISUAL ANIMATION
// =================================================================
function animatePipelineStep(stepNames = []) {
  // Reset all steps first
  document.querySelectorAll('.step-node').forEach(node => {
    node.className = 'step-node';
  });
  document.querySelectorAll('.step-line').forEach(line => {
    line.className = 'step-line';
  });

  const stepMap = {
    'http': 'stepNodeHttp',
    'perf': 'stepNodePerf',
    'val': 'stepNodeVal',
    'handler': 'stepNodeHandler',
    'db': 'stepNodeDb',
    'event': 'stepNodeEvent'
  };

  stepNames.forEach((step, idx) => {
    setTimeout(() => {
      const nodeId = stepMap[step];
      const nodeEl = document.getElementById(nodeId);
      if (nodeEl) {
        nodeEl.classList.add('active', 'glow-success');
      }

      // Kích hoạt đường nối
      if (idx > 0) {
        const lineEl = document.getElementById(`line${idx}`);
        if (lineEl) lineEl.classList.add('active');
      }
    }, idx * 120);
  });
}

function highlightPipelineFailure(step) {
  const stepMap = {
    'val': 'stepNodeVal',
    'db': 'stepNodeDb'
  };
  const nodeId = stepMap[step];
  const nodeEl = document.getElementById(nodeId);
  if (nodeEl) {
    nodeEl.classList.remove('glow-success');
    nodeEl.classList.add('glow-error');
  }
}

// =================================================================
// 9. VALIDATION & TOAST UTILITIES
// =================================================================
function handleApiErrors(errData) {
  const alertBox = document.getElementById('formAlertBox');
  let messages = [];

  if (errData.errors) {
    for (const [key, msgs] of Object.entries(errData.errors)) {
      const field = key.toLowerCase();
      const errEl = document.getElementById(
        field.includes('name') ? 'errName' :
        field.includes('sku') ? 'errSku' :
        field.includes('price') ? 'errPrice' :
        field.includes('stock') ? 'errStock' : null
      );
      if (errEl) {
        errEl.textContent = msgs[0];
      }
      messages.push(...msgs);
    }
  } else if (errData.message || errData.title) {
    messages.push(errData.message || errData.title);
  }

  if (messages.length > 0) {
    alertBox.className = 'alert-box error';
    alertBox.innerHTML = `<strong>⚠️ Lỗi xác thực (ValidationBehavior):</strong><br>• ${messages.join('<br>• ')}`;
    alertBox.classList.remove('hidden');
    showToast('Dữ liệu không hợp lệ. Vui lòng kiểm tra lại form.', 'error');
  }
}

function clearValidationErrors() {
  document.querySelectorAll('.error-msg').forEach(el => el.textContent = '');
  const alertBox = document.getElementById('formAlertBox');
  alertBox.className = 'alert-box hidden';
  alertBox.innerHTML = '';
}

function showToast(message, type = 'info') {
  const container = document.getElementById('toastContainer');
  const toast = document.createElement('div');
  toast.className = `toast ${type}`;

  const icon = type === 'success' ? '✅' : type === 'error' ? '❌' : 'ℹ️';
  toast.innerHTML = `<span>${icon}</span><span>${escapeHtml(message)}</span>`;

  container.appendChild(toast);
  setTimeout(() => {
    toast.style.opacity = '0';
    toast.style.transform = 'translateX(40px)';
    toast.style.transition = 'all 0.3s ease';
    setTimeout(() => toast.remove(), 300);
  }, 4000);
}

function escapeHtml(text) {
  if (text === null || text === undefined) return '';
  return String(text)
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;')
    .replace(/'/g, '&#039;');
}
