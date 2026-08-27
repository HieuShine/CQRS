// ==========================================================================
// CQRS STUDIO LEVEL 2 - CLIENT CONTROLLER (OFFSET & KEYSET PAGINATION)
// ==========================================================================

let paginationMode = 'offset'; // 'offset' | 'keyset'
let currentPage = 1;
const pageSize = 8;
let searchDebounceTimer = null;
let statsInterval = null;

// Keyset Pagination State (Cursors history)
let cursorHistory = []; // Stack of { lastDate, lastId } for Back navigation
let currentCursor = { lastDate: null, lastId: null };
let nextCursor = { lastDate: null, lastId: null };
let hasMoreKeyset = false;

document.addEventListener('DOMContentLoaded', () => {
    loadStats();
    loadProducts(1);
    loadActivities();

    statsInterval = setInterval(() => {
        loadStats();
        loadActivities();
    }, 2500);
});

// ==========================================================================
// 1. DATABASE STATS MONITOR
// ==========================================================================
async function loadStats() {
    try {
        const res = await fetch('/api/database-stats');
        if (!res.ok) return;
        const data = await res.json();

        document.getElementById('writeCountVal').textContent = (data.writeDbCount || 0).toLocaleString();
        document.getElementById('readCountVal').textContent = (data.readDbCount || 0).toLocaleString();
        document.getElementById('writeSizeVal').textContent = data.writeDbSizeFormatted || '0 B';
        document.getElementById('readSizeVal').textContent = data.readDbSizeFormatted || '0 B';
        document.getElementById('commandsCountVal').textContent = (data.totalCommands || 0).toLocaleString();
        document.getElementById('queriesCountVal').textContent = (data.totalQueries || 0).toLocaleString();

        const syncPill = document.getElementById('syncStatusPill');
        if (data.isInSync) {
            syncPill.textContent = 'Đồng bộ 100% (2 DB Khớp)';
            syncPill.style.background = 'rgba(16, 185, 129, 0.12)';
            syncPill.style.color = '#10B981';
        } else {
            const diff = Math.abs(data.writeDbCount - data.readDbCount);
            syncPill.textContent = `Đang đồng bộ (Lệch: ${diff} SP)`;
            syncPill.style.background = 'rgba(245, 158, 11, 0.15)';
            syncPill.style.color = '#F59E0B';
        }

        const syncSelect = document.getElementById('syncModeSelect');
        if (syncSelect.value !== data.syncMode) {
            syncSelect.value = data.syncMode;
        }

        const modeDesc = document.getElementById('syncModeDesc');
        if (data.syncMode === 'Eventual') {
            modeDesc.textContent = `Queue Trễ ${data.eventualDelayMs}ms (Eventual Consistency)`;
            modeDesc.style.color = '#F59E0B';
        } else {
            modeDesc.textContent = 'MediatR In-Process Notification (Tức thời)';
            modeDesc.style.color = '#9CA3AF';
        }
    } catch (err) {
        console.error('Lỗi khi tải DB Stats:', err);
    }
}

async function changeSyncMode() {
    const mode = document.getElementById('syncModeSelect').value;
    try {
        await fetch('/api/database-stats/sync-mode', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ syncMode: mode, eventualDelayMs: mode === 'Eventual' ? 1500 : 0 })
        });
        loadStats();
        loadActivities();
    } catch (err) {
        console.error(err);
    }
}

// ==========================================================================
// 2. PAGINATION SWITCHER & QUERY HANDLERS
// ==========================================================================
function switchPaginationMode(mode) {
    paginationMode = mode;
    document.getElementById('tabOffset').classList.toggle('active', mode === 'offset');
    document.getElementById('tabKeyset').classList.toggle('active', mode === 'keyset');

    if (mode === 'offset') {
        loadProducts(1);
    } else {
        cursorHistory = [];
        currentCursor = { lastDate: null, lastId: null };
        loadProductsKeyset(null, null);
    }
}

function reloadCurrentMode() {
    if (paginationMode === 'offset') {
        loadProducts(1);
    } else {
        cursorHistory = [];
        currentCursor = { lastDate: null, lastId: null };
        loadProductsKeyset(null, null);
    }
}

// 2.1 OFFSET PAGINATION (SKIP / TAKE)
async function loadProducts(page = 1) {
    currentPage = page;
    const searchTerm = document.getElementById('searchInput').value.trim();
    const category = document.getElementById('categoryFilter').value;
    const stockStatus = document.getElementById('stockFilter').value;

    const params = new URLSearchParams({ pageNumber: page, pageSize: pageSize });
    if (searchTerm) params.append('searchTerm', searchTerm);
    if (category && category !== 'Tất cả') params.append('category', category);
    if (stockStatus && stockStatus !== 'All') params.append('stockStatus', stockStatus);

    try {
        const res = await fetch(`/api/products?${params.toString()}`);
        if (!res.ok) throw new Error('Không thể tải sản phẩm');
        const data = await res.json();

        document.getElementById('queryTimingBadge').textContent = `Offset Query: ${data.queryTimeMs || 0}ms`;
        renderProductTable(data.items || []);
        renderOffsetPagination(data);
    } catch (err) {
        console.error(err);
    }
}

function renderOffsetPagination(data) {
    const bar = document.getElementById('paginationBar');
    if (!data || data.totalCount === 0) {
        bar.innerHTML = '<span>0 sản phẩm</span>';
        return;
    }

    const start = (data.pageNumber - 1) * data.pageSize + 1;
    const end = Math.min(data.pageNumber * data.pageSize, data.totalCount);

    bar.innerHTML = `
        <span>Hiển thị ${start}-${end} / ${data.totalCount.toLocaleString()} sản phẩm (Offset Skip/Take)</span>
        <div style="display: flex; gap: 6px;">
            <button class="page-btn" ${!data.hasPreviousPage ? 'disabled' : ''} onclick="loadProducts(${data.pageNumber - 1})">← Trang trước</button>
            <span style="padding: 6px 10px; font-weight: 600;">Trang ${data.pageNumber} / ${data.totalPages}</span>
            <button class="page-btn" ${!data.hasNextPage ? 'disabled' : ''} onclick="loadProducts(${data.pageNumber + 1})">Trang sau →</button>
        </div>
    `;
}

// 2.2 KEYSET PAGINATION (CURSOR / SEEK INDEX)
async function loadProductsKeyset(cursorDate, cursorId, isBackward = false) {
    const searchTerm = document.getElementById('searchInput').value.trim();
    const category = document.getElementById('categoryFilter').value;
    const stockStatus = document.getElementById('stockFilter').value;

    const params = new URLSearchParams({ pageSize: pageSize });
    if (cursorDate) params.append('lastCreatedAt', cursorDate);
    if (cursorId) params.append('lastId', cursorId);
    if (searchTerm) params.append('searchTerm', searchTerm);
    if (category && category !== 'Tất cả') params.append('category', category);
    if (stockStatus && stockStatus !== 'All') params.append('stockStatus', stockStatus);

    try {
        const res = await fetch(`/api/products/keyset?${params.toString()}`);
        if (!res.ok) throw new Error('Không thể tải Keyset');
        const data = await res.json();

        document.getElementById('queryTimingBadge').textContent = `⚡ Keyset Index: ${data.queryTimeMs || 0}ms`;
        renderProductTable(data.items || []);

        hasMoreKeyset = data.hasMore;
        nextCursor = { lastDate: data.nextCursorCreatedAt, lastId: data.nextCursorId };

        renderKeysetPagination(data);
    } catch (err) {
        console.error(err);
    }
}

function nextKeysetPage() {
    if (!hasMoreKeyset || !nextCursor.lastDate) return;
    cursorHistory.push({ ...currentCursor });
    currentCursor = { ...nextCursor };
    loadProductsKeyset(currentCursor.lastDate, currentCursor.lastId);
}

function prevKeysetPage() {
    if (cursorHistory.length === 0) return;
    const prev = cursorHistory.pop();
    currentCursor = prev;
    loadProductsKeyset(prev.lastDate, prev.lastId, true);
}

function renderKeysetPagination(data) {
    const bar = document.getElementById('paginationBar');
    const canGoBack = cursorHistory.length > 0;
    const cursorText = currentCursor.lastDate ? `Cursor: ${currentCursor.lastDate.substring(11, 23)}` : 'Cursor: [Bắt đầu]';

    bar.innerHTML = `
        <div class="keyset-controls">
            <span class="keyset-cursor-info">⚡ Keyset Index Seek | ${cursorText}</span>
            <div style="display: flex; gap: 8px; align-items: center;">
                <button class="page-btn" ${!canGoBack ? 'disabled' : ''} onclick="prevKeysetPage()">← Cursor Trước</button>
                <span style="font-size: 11px; color: var(--text-muted);">Tập ${cursorHistory.length + 1}</span>
                <button class="page-btn btn-chip-primary" ${!hasMoreKeyset ? 'disabled' : ''} onclick="nextKeysetPage()">Tải Cursor Sau ⚡ →</button>
            </div>
        </div>
    `;
}

function renderProductTable(items) {
    const tbody = document.getElementById('productTableBody');
    if (!items || items.length === 0) {
        tbody.innerHTML = '<tr><td colspan="6" class="text-center" style="padding: 24px; color: var(--text-muted);">Không tìm thấy sản phẩm nào trong Read DB.</td></tr>';
        return;
    }

    tbody.innerHTML = items.map(p => `
        <tr>
            <td>
                <div class="product-cell">
                    <span class="product-name">${escapeHtml(p.name)}</span>
                    <span class="sku-badge">${escapeHtml(p.category || '')}</span>
                </div>
            </td>
            <td><span class="sku-badge">${escapeHtml(p.sku)}</span></td>
            <td>${escapeHtml(p.category || 'Mặc định')}</td>
            <td><span class="price-text">${escapeHtml(p.formattedPrice || (p.price.toLocaleString() + ' đ'))}</span></td>
            <td><span class="badge-stock ${p.stockStatus}">${escapeHtml(p.stockBadgeText || p.stockQuantity)}</span></td>
            <td>
                <div class="table-actions">
                    <button class="btn-table btn-edit" onclick="editProduct('${p.id}')">Sửa</button>
                    <button class="btn-table btn-delete" onclick="deleteProduct('${p.id}', '${escapeHtml(p.name)}')">Xóa</button>
                </div>
            </td>
        </tr>
    `).join('');
}

function debounceSearch() {
    clearTimeout(searchDebounceTimer);
    searchDebounceTimer = setTimeout(() => {
        reloadCurrentMode();
    }, 250);
}

// ==========================================================================
// 3. COMMAND: CREATE, UPDATE, DELETE
// ==========================================================================
async function handleFormSubmit(e) {
    e.preventDefault();
    const id = document.getElementById('productId').value;
    const isEdit = !!id;

    const payload = {
        name: document.getElementById('productName').value.trim(),
        sku: document.getElementById('productSku').value.trim(),
        category: document.getElementById('productCategory').value,
        price: parseFloat(document.getElementById('productPrice').value),
        stockQuantity: parseInt(document.getElementById('productStock').value, 10),
        description: document.getElementById('productDesc').value.trim()
    };

    if (isEdit) payload.id = id;

    try {
        const url = isEdit ? `/api/products/${id}` : '/api/products';
        const method = isEdit ? 'PUT' : 'POST';

        const res = await fetch(url, {
            method: method,
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(payload)
        });

        const resData = await res.json();
        if (!res.ok) {
            let errMsg = resData.title || resData.message || 'Lỗi xử lý Command';
            if (resData.errors) {
                const errList = Object.entries(resData.errors).map(([k, v]) => `• ${v.join(', ')}`).join('\n');
                errMsg += `\n${errList}`;
            }
            alert(errMsg);
            return;
        }

        resetForm();
        loadStats();
        reloadCurrentMode();
        loadActivities();
    } catch (err) {
        console.error(err);
        alert('Lỗi kết nối máy chủ!');
    }
}

async function editProduct(id) {
    try {
        const res = await fetch(`/api/products/${id}`);
        if (!res.ok) return;
        const p = await res.json();

        document.getElementById('productId').value = p.id;
        document.getElementById('productName').value = p.name;
        document.getElementById('productSku').value = p.sku;
        document.getElementById('productCategory').value = p.category;
        document.getElementById('productPrice').value = p.price;
        document.getElementById('productStock').value = p.stockQuantity;
        document.getElementById('productDesc').value = '';

        document.getElementById('formTitle').textContent = '✏️ Sửa sản phẩm (Cập nhật Write DB)';
        document.getElementById('submitBtn').innerHTML = '<span>💾</span> Cập nhật Command';
        document.getElementById('cancelEditBtn').style.display = 'inline-block';
        window.scrollTo({ top: 400, behavior: 'smooth' });
    } catch (err) {
        console.error(err);
    }
}

async function deleteProduct(id, name) {
    if (!confirm(`Bạn có chắc chắn muốn xóa sản phẩm "${name}" khỏi Write DB không?`)) return;

    try {
        const res = await fetch(`/api/products/${id}`, { method: 'DELETE' });
        if (res.ok) {
            loadStats();
            reloadCurrentMode();
            loadActivities();
        }
    } catch (err) {
        console.error(err);
    }
}

function resetForm() {
    document.getElementById('productId').value = '';
    document.getElementById('productForm').reset();
    document.getElementById('formTitle').textContent = '✍️ Gửi Command (Ghi vào Write DB)';
    document.getElementById('submitBtn').innerHTML = '<span>🚀</span> Gửi Command Lưu Write DB';
    document.getElementById('cancelEditBtn').style.display = 'none';
}

function quickFillForm() {
    const rand = Math.floor(100 + Math.random() * 900);
    document.getElementById('productName').value = `Bàn phím cơ Custom Aluminum v${rand}`;
    document.getElementById('productSku').value = `SKU-KEY-${rand}`;
    document.getElementById('productPrice').value = 2450000;
    document.getElementById('productStock').value = Math.random() > 0.5 ? 4 : 25;
    document.getElementById('productCategory').value = 'Bàn phím cơ & Chuột';
    document.getElementById('productDesc').value = 'Bàn phím nhôm CNC nguyên khối kết nối Bluetooth 5.1/2.4Ghz.';
}

// ==========================================================================
// 4. BULK SEED & BENCHMARKS
// ==========================================================================
async function seedBulk(count, clearExisting = false) {
    const btn = event.target;
    const oldText = btn.textContent;
    btn.textContent = '⏳ Đang nạp...';
    btn.disabled = true;

    try {
        const res = await fetch('/api/products/seed-bulk', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ count, clearExisting })
        });
        if (res.ok) {
            loadStats();
            reloadCurrentMode();
            loadActivities();
        }
    } catch (err) {
        console.error(err);
    } finally {
        btn.textContent = oldText;
        btn.disabled = false;
    }
}

async function runBenchmark() {
    const btn = document.getElementById('benchmarkBtn');
    btn.innerHTML = '<span>⏳</span> Đang test 50 queries...';
    btn.disabled = true;

    try {
        const res = await fetch('/api/products/benchmark', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ iterations: 50 })
        });
        const result = await res.json();

        if (res.ok) {
            document.getElementById('benchmarkPanel').style.display = 'flex';
            document.getElementById('benchmarkTitle').textContent = '📊 Benchmark Hiệu Năng: Read DB vs Write DB';
            document.getElementById('benchmarkSummary').textContent = result.summaryText;

            document.getElementById('benchmarkMetrics').innerHTML = `
                <div class="metric-card metric-write">
                    <span class="metric-title">Write DB (Entity Scan & Compute)</span>
                    <div class="metric-num">${result.writeDbAvgTimeMs} ms</div>
                    <span class="metric-sub">Phải nạp Entity + runtime format</span>
                </div>
                <div class="metric-card metric-read">
                    <span class="metric-title">Read DB (Flat Model & Index)</span>
                    <div class="metric-num text-success">${result.readDbAvgTimeMs} ms</div>
                    <span class="metric-sub">SearchVector + AsNoTracking</span>
                </div>
                <div class="metric-card metric-boost">
                    <span class="metric-title">Tốc Độ Cải Thiện</span>
                    <div class="metric-num text-accent">+${result.speedupPercent}%</div>
                    <span class="metric-sub">Nhanh hơn rõ rệt khi DB lớn</span>
                </div>
            `;

            document.getElementById('benchmarkDetailsTable').innerHTML = `
                <table style="width: 100%; border-collapse: collapse; margin-top: 8px;">
                    <thead>
                        <tr style="color: var(--text-muted); text-align: left; border-bottom: 1px solid var(--border-color);">
                            <th style="padding: 6px;">Từ khóa</th>
                            <th style="padding: 6px;">Write DB</th>
                            <th style="padding: 6px;">Read DB (Flat)</th>
                            <th style="padding: 6px;">Kết quả</th>
                        </tr>
                    </thead>
                    <tbody>
                        ${result.details.map(d => `
                            <tr style="border-bottom: 1px solid rgba(255,255,255,0.04);">
                                <td style="padding: 6px; color: #A5B4FC;">"${escapeHtml(d.queryTerm)}"</td>
                                <td style="padding: 6px; color: #F59E0B;">${d.writeDbMs} ms</td>
                                <td style="padding: 6px; color: #10B981;">${d.readDbMs} ms</td>
                                <td style="padding: 6px; color: var(--text-muted);">${d.resultCount} SP</td>
                            </tr>
                        `).join('')}
                    </tbody>
                </table>
            `;
            loadActivities();
        }
    } catch (err) {
        console.error(err);
    } finally {
        btn.innerHTML = '<span>⚡</span> Benchmark: Read DB vs Write DB';
        btn.disabled = false;
    }
}

async function runPaginationBenchmark() {
    const btn = document.getElementById('benchmarkKeysetBtn');
    btn.innerHTML = '<span>⏳</span> Đang test Trang 50+...';
    btn.disabled = true;

    try {
        const res = await fetch('/api/products/benchmark-pagination', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ targetDeepPage: 50, pageSize: 10 })
        });
        const result = await res.json();

        if (res.ok) {
            document.getElementById('benchmarkPanel').style.display = 'flex';
            document.getElementById('benchmarkTitle').textContent = '🎯 Benchmark Phân Trang: Offset (Skip) vs Keyset (Seek Index)';
            document.getElementById('benchmarkSummary').textContent = result.summaryText;

            document.getElementById('benchmarkMetrics').innerHTML = `
                <div class="metric-card metric-write">
                    <span class="metric-title">Offset (Skip ${result.recordsSkippedInOffset.toLocaleString()} bản ghi)</span>
                    <div class="metric-num">${result.offsetTimeMs} ms</div>
                    <span class="metric-sub">Phải quét tuần tự O(N)</span>
                </div>
                <div class="metric-card metric-read">
                    <span class="metric-title">Keyset (Seek Composite Index)</span>
                    <div class="metric-num text-success">${result.keysetTimeMs} ms</div>
                    <span class="metric-sub">Nhảy trực tiếp O(1) qua B-Tree</span>
                </div>
                <div class="metric-card metric-boost">
                    <span class="metric-title">Tốc Độ Cải Thiện</span>
                    <div class="metric-num text-accent">+${result.speedupPercent}%</div>
                    <span class="metric-sub">Không bị suy giảm khi trang sâu</span>
                </div>
            `;

            document.getElementById('benchmarkDetailsTable').innerHTML = `
                <div style="padding: 12px; background: rgba(99,102,241,0.08); border-radius: 8px; font-size: 13px; color: var(--text-secondary); line-height: 1.5;">
                    💡 <strong>Giải thích cơ chế:</strong> ${escapeHtml(result.explanation)}
                </div>
            `;
            loadActivities();
        }
    } catch (err) {
        console.error(err);
    } finally {
        btn.innerHTML = '<span>🎯</span> Benchmark: Offset vs Keyset Index';
        btn.disabled = false;
    }
}

function closeBenchmark() {
    document.getElementById('benchmarkPanel').style.display = 'none';
}

// ==========================================================================
// 5. LIVE ACTIVITIES STREAM
// ==========================================================================
async function loadActivities() {
    try {
        const res = await fetch('/api/activities?limit=15');
        if (!res.ok) return;
        const logs = await res.json();

        const stream = document.getElementById('logStream');
        if (!logs || logs.length === 0) {
            stream.innerHTML = '<div class="log-empty">Chưa có hoạt động nào. Hãy thử thêm sản phẩm hoặc tìm kiếm!</div>';
            return;
        }

        stream.innerHTML = logs.map(log => `
            <div class="log-entry ${log.status}">
                <div class="log-top">
                    <span class="log-title ${log.status === 'Success' ? 'text-success' : (log.status === 'Warning' ? 'text-accent' : '')}">${escapeHtml(log.title)}</span>
                    <span class="log-time">${escapeHtml(log.timestamp)}</span>
                </div>
                <div class="log-detail">${escapeHtml(log.detail)}</div>
            </div>
        `).join('');
    } catch (err) {
        console.error(err);
    }
}

async function clearLogs() {
    try {
        await fetch('/api/activities/clear', { method: 'DELETE' });
        loadActivities();
    } catch (err) {
        console.error(err);
    }
}

function toggleTheme() {
    const html = document.documentElement;
    const current = html.getAttribute('data-theme') || 'dark';
    const next = current === 'dark' ? 'light' : 'dark';
    html.setAttribute('data-theme', next);
}

function escapeHtml(str) {
    if (!str) return '';
    return str
        .replace(/&/g, "&amp;")
        .replace(/</g, "&lt;")
        .replace(/>/g, "&gt;")
        .replace(/"/g, "&quot;")
        .replace(/'/g, "&#039;");
}
