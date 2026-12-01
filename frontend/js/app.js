const API = window.CLOUDSPEND_API_BASE;
const $ = (s) => document.querySelector(s);
const money = (v) => new Intl.NumberFormat(undefined, {style:"currency",currency:"USD"}).format(Number(v||0));
const today = new Date().toISOString().slice(0,10);
document.querySelector('[name="expenseDate"]').value = today;

async function request(path, options={}) {
  const res = await fetch(API + path, options);
  if (!res.ok) {
    const text = await res.text();
    throw new Error(text || `Request failed (${res.status})`);
  }
  if (res.status === 204) return null;
  return res.json();
}

async function load() {
  try {
    const filter = $("#filter").value;
    const list = await request("/api/expenses" + (filter ? "?category="+encodeURIComponent(filter) : ""));
    renderList(list);
    const summary = await request("/api/expenses/summary");
    $("#total").textContent = money(summary.total);
    $("#count").textContent = summary.count;
    $("#categories").innerHTML = (summary.categories||[]).map(c =>
      `<div class="category"><span>${escapeHtml(c.category)} <small>${c.count} items</small></span><strong>${money(c.total)}</strong></div>`).join("") || "<p>No expenses this month.</p>";
    $("#list-message").textContent = "";
  } catch (e) { $("#list-message").textContent = e.message; }
}
function renderList(items) {
  $("#expenses").innerHTML = items.map(x => `<tr>
    <td>${escapeHtml(x.expenseDate)}</td><td>${escapeHtml(x.title)}</td><td>${escapeHtml(x.category)}</td>
    <td>${money(x.amount)}</td><td>${x.receiptKey ? `<button class="link" data-receipt="${escapeHtml(x.receiptKey)}">Open</button>` : "—"}</td>
    <td><button class="small" data-edit="${x.id}">Edit</button> <button class="small danger" data-delete="${x.id}">Delete</button></td></tr>`).join("");
}
function escapeHtml(s) { return String(s??"").replace(/[&<>"']/g, c => ({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c])); }

$("#expense-form").addEventListener("submit", async e => {
  e.preventDefault();
  const form = new FormData(e.target);
  const message = $("#form-message");
  message.textContent = "Saving...";
  try {
    let receiptKey = null;
    const file = $("#receipt").files[0];
    if (file) {
      if (file.size > 10_000_000) throw new Error("Maximum file size is 10 MB.");
      // 1) ask the API for a short-lived pre-signed URL (tiny JSON request)
      const presign = await request("/api/receipts/presign", {method:"POST", headers:{"Content-Type":"application/json"},
        body:JSON.stringify({fileName:file.name, contentType:file.type, size:file.size})});
      // 2) upload the file straight to Cloudflare R2; it never passes through the API container
      const put = await fetch(presign.uploadUrl, {method:"PUT", headers:{"Content-Type":presign.contentType}, body:file});
      if (!put.ok) throw new Error("Receipt upload to storage failed ("+put.status+").");
      receiptKey = presign.key;
    }
    const body = {title:form.get("title"), amount:Number(form.get("amount")), category:form.get("category"),
      expenseDate:form.get("expenseDate"), notes:form.get("notes")||null, receiptKey};
    await request("/api/expenses", {method:"POST", headers:{"Content-Type":"application/json"}, body:JSON.stringify(body)});
    e.target.reset(); $("#receipt").value=""; document.querySelector('[name="expenseDate"]').value=today;
    message.textContent="Expense saved."; await load();
  } catch(err) { message.textContent=err.message; }
});
$("#expenses").addEventListener("click", async e => {
  const del = e.target.dataset.delete, edit = e.target.dataset.edit, receipt = e.target.dataset.receipt;
  try {
    if (del && confirm("Delete this expense?")) { await request("/api/expenses/"+del,{method:"DELETE"}); await load(); }
    if (edit) {
      const item = await request("/api/expenses/"+edit);
      const title=prompt("Title",item.title); if(title===null) return;
      const amount=prompt("Amount",item.amount); if(amount===null) return;
      const category=prompt("Category",item.category); if(category===null) return;
      const date=prompt("Date (YYYY-MM-DD)",item.expenseDate); if(date===null) return;
      const notes=prompt("Notes",item.notes||"");
      await request("/api/expenses/"+edit,{method:"PUT",headers:{"Content-Type":"application/json"},body:JSON.stringify({title,amount:Number(amount),category,expenseDate:date,notes,receiptKey:item.receiptKey})});
      await load();
    }
    if(receipt) { const data=await request("/api/receipts/"+encodeURIComponent(receipt)); window.open(data.url,"_blank","noopener"); }
  } catch(err) { alert(err.message); }
});
$("#filter").addEventListener("change",load);
$("#refresh").addEventListener("click",load);
load();
