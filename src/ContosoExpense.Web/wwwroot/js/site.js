(function () {
	var toggles = document.querySelectorAll("[data-sidebar-toggle]");
	if (!toggles.length) {
		return;
	}

	function toggleSidebar() {
		document.body.classList.toggle("sidebar-open");
	}

	for (var i = 0; i < toggles.length; i++) {
		toggles[i].addEventListener("click", toggleSidebar);
	}

	document.addEventListener("click", function (event) {
		var sidebar = document.getElementById("dashboardSidebar");
		if (!sidebar || !document.body.classList.contains("sidebar-open")) {
			return;
		}

		var clickInsideSidebar = sidebar.contains(event.target);
		var clickedToggle = event.target.closest("[data-sidebar-toggle]") !== null;
		if (!clickInsideSidebar && !clickedToggle) {
			document.body.classList.remove("sidebar-open");
		}
	});
})();
