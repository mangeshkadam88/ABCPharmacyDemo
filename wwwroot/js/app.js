// ABC Pharmacy - Medicine Tracker SPA
// jQuery for DOM manipulation and AJAX, Bootstrap 5 for styling + modal/toast components.

const API_BASE = "/api";
const LOW_STOCK_THRESHOLD = 10;
const EXPIRY_WARNING_DAYS = 30;

let medicineBeingSold = null; // { id, fullName, quantity }
let searchDebounceHandle = null;

// Bootstrap component instances (created once, reused)
const addMedicineModal = new bootstrap.Modal("#addMedicineModal");
const sellModal = new bootstrap.Modal("#sellModal");
const salesModal = new bootstrap.Modal("#salesModal");
const liveToast = new bootstrap.Toast("#liveToast", { delay: 3000 });

// ---------- Helpers ----------

function daysUntil(dateStr) {
  const today = new Date();
  today.setHours(0, 0, 0, 0);
  const target = new Date(dateStr);
  target.setHours(0, 0, 0, 0);
  return Math.round((target - today) / (1000 * 60 * 60 * 24));
}

function formatDate(dateStr) {
  return new Date(dateStr).toLocaleDateString(undefined, { year: "numeric", month: "short", day: "numeric" });
}

function formatPrice(value) {
  return Number(value).toFixed(2);
}

function showToast(message, isError = false) {
  const $toast = $("#liveToast");
  $toast.removeClass("text-bg-success text-bg-danger")
        .addClass(isError ? "text-bg-danger" : "text-bg-success");
  $("#liveToastBody").text(message);
  liveToast.show();
}

// ---------- API helpers (jQuery.ajax) ----------

function apiGet(path) {
  return $.get(`${API_BASE}${path}`);
}

function apiPost(path, data) {
  return $.ajax({
    url: `${API_BASE}${path}`,
    method: "POST",
    contentType: "application/json",
    data: JSON.stringify(data),
  });
}

function apiDelete(path) {
  return $.ajax({ url: `${API_BASE}${path}`, method: "DELETE" });
}

function ajaxErrorMessage(jqXHR, fallback) {
  return (jqXHR.responseText && jqXHR.responseText.trim()) || fallback;
}

// ---------- Rendering ----------

function renderMedicines(medicines) {
  const $body = $("#medicineTableBody").empty();

  if (!medicines.length) {
    $("#emptyState").removeClass("d-none");
    return;
  }
  $("#emptyState").addClass("d-none");

  medicines.forEach((med) => {
    const isExpiringSoon = daysUntil(med.expiryDate) < EXPIRY_WARNING_DAYS;
    const isLowStock = med.quantity < LOW_STOCK_THRESHOLD;

    const rowClasses = [];
    if (isExpiringSoon) rowClasses.push("table-danger");
    if (isLowStock) rowClasses.push("table-warning");

    let nameCell = med.fullName;

    const $row = $(`
      <tr class="${rowClasses.join(" ")}">
        <td>${nameCell}</td>
        <td>${med.brand}</td>
        <td>${formatDate(med.expiryDate)}</td>
        <td>${med.quantity}</td>
        <td>${formatPrice(med.price)}</td>
        <td class="text-end">
          <button class="btn btn-sm btn-outline-success" data-action="sell">Sell</button>
          <button class="btn btn-sm btn-outline-danger" data-action="delete">Delete</button>
        </td>
      </tr>
    `);

    $row.find('[data-action="sell"]').on("click", () => openSellModal(med));
    $row.find('[data-action="delete"]').on("click", () => deleteMedicine(med));

    $body.append($row);
  });
}

// ---------- Data loading ----------

function loadMedicines() {
  const query = $("#searchBox").val().trim();
  const path = query ? `/medicines?query=${encodeURIComponent(query)}` : "/medicines";
  apiGet(path)
    .done(renderMedicines)
    .fail((jqXHR) => showToast(ajaxErrorMessage(jqXHR, "Failed to load medicines."), true));
}

function loadSales() {
  apiGet("/sales").done((sales) => {
    const $body = $("#salesTableBody").empty();
    if (!sales.length) {
      $("#salesEmptyState").removeClass("d-none");
      return;
    }
    $("#salesEmptyState").addClass("d-none");
    sales.forEach((sale) => {
      $body.append(`
        <tr>
          <td>${sale.medicineName}</td>
          <td>${sale.quantitySold}</td>
          <td> ${formatPrice(sale.unitPrice)}</td>
          <td> ${formatPrice(sale.totalAmount)}</td>
          <td>${formatDate(sale.saleDate)}</td>
        </tr>
      `);
    });
  }).fail((jqXHR) => showToast(ajaxErrorMessage(jqXHR, "Failed to load sale records."), true));
}

// ---------- Add medicine ----------

function openAddModal() {
  $("#addMedicineForm")[0].reset();
  $("#addMedicineError").addClass("d-none").text("");
  addMedicineModal.show();
}

function handleAddSubmit(evt) {
  evt.preventDefault();
  $("#addMedicineError").addClass("d-none").text("");

  const $form = $("#addMedicineForm");
  const payload = {
    fullName: $form.find('[name="fullName"]').val().trim(),
    notes: $form.find('[name="notes"]').val().trim(),
    expiryDate: $form.find('[name="expiryDate"]').val(),
    quantity: Number($form.find('[name="quantity"]').val()),
    price: Number($form.find('[name="price"]').val()),
    brand: $form.find('[name="brand"]').val().trim(),
  };

  apiPost("/medicines", payload)
    .done(() => {
      addMedicineModal.hide();
      showToast("Medicine added successfully.");
      loadMedicines();
    })
    .fail((jqXHR) => {
      $("#addMedicineError").removeClass("d-none").text(ajaxErrorMessage(jqXHR, "Could not add medicine."));
    });
}

// ---------- Sell medicine ----------

function openSellModal(medicine) {
  medicineBeingSold = medicine;
  $("#sellError").addClass("d-none").text("");
  $("#sellMedicineName").text(`${medicine.fullName} (${medicine.quantity} in stock)`);
  const $form = $("#sellForm")[0];
  $form.reset();
  $form.quantitySold.max = medicine.quantity;
  sellModal.show();
}

function handleSellSubmit(evt) {
  evt.preventDefault();
  $("#sellError").addClass("d-none").text("");

  const quantitySold = Number($("#sellForm").find('[name="quantitySold"]').val());

  apiPost("/sales", { medicineId: medicineBeingSold.id, quantitySold })
    .done(() => {
      sellModal.hide();
      showToast("Sale recorded.");
      loadMedicines();
    })
    .fail((jqXHR) => {
      $("#sellError").removeClass("d-none").text(ajaxErrorMessage(jqXHR, "Could not record sale."));
    });
}

// ---------- Delete medicine ----------

function deleteMedicine(medicine) {
  if (!confirm(`Remove "${medicine.fullName}" from the system?`)) return;
  apiDelete(`/medicines/${medicine.id}`)
    .done(() => {
      showToast("Medicine removed.");
      loadMedicines();
    })
    .fail((jqXHR) => showToast(ajaxErrorMessage(jqXHR, "Could not remove medicine."), true));
}

// ---------- Wire up events ----------

$(function () {
  $("#btnAddMedicine").on("click", openAddModal);
  $("#addMedicineForm").on("submit", handleAddSubmit);

  $("#sellForm").on("submit", handleSellSubmit);

  $("#btnViewSales").on("click", () => {
    loadSales();
    salesModal.show();
  });

  $("#searchBox").on("input", () => {
    clearTimeout(searchDebounceHandle);
    searchDebounceHandle = setTimeout(loadMedicines, 250);
  });

  loadMedicines();
});
