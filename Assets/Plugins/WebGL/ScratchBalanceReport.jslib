mergeInto(LibraryManager.library, {
  ScratchBalancePublish: function (json) {
    var payload = JSON.parse(UTF8ToString(json));
    window.scratchaholicBalanceQA = payload;
    var status = document.getElementById("scratch-balance-output");
    if (!status) {
      status = document.createElement("pre");
      status.id = "scratch-balance-output";
      status.setAttribute("role", "status");
      status.style.cssText = "position:fixed;left:8px;top:8px;z-index:2000;padding:7px;background:#111;color:#fff;pointer-events:none";
      document.body.appendChild(status);
    }
    status.textContent = "Scratchaholic QA · " + payload.successes + "/" + payload.requested +
      " completate · media " + payload.meanTickets.toFixed(2) + " biglietti, " +
      (payload.meanSeconds / 60).toFixed(2) + " min · " + payload.cadence +
      (payload.done ? " · terminato" : " · in corso");
    window.dispatchEvent(new CustomEvent("scratchaholic-balance-qa", {detail: payload}));
  }
});
