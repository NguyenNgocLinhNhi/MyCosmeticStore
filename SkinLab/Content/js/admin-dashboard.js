document.addEventListener("DOMContentLoaded", function () {
    fetch("/Admin/Dashboard/GetRevenueData")
        .then(res => res.json())
        .then(data => {
            const labels = data.map(x => x.Date);
            const values = data.map(x => x.Revenue);

            const ctx = document.getElementById("revenueChart").getContext("2d");
            new Chart(ctx, {
                type: "line",
                data: {
                    labels: labels,
                    datasets: [{
                        label: "Doanh thu (₫)",
                        data: values,
                        borderColor: "#f48fb1",
                        backgroundColor: "rgba(244,143,177,0.2)",
                        fill: true,
                        tension: 0.4,
                        borderWidth: 3
                    }]
                },
                options: {
                    scales: {
                        x: { ticks: { color: "#ccc" } },
                        y: { ticks: { color: "#ccc" } }
                    },
                    plugins: {
                        legend: { labels: { color: "#fff" } },
                        tooltip: {
                            callbacks: {
                                label: (context) =>
                                    `${context.parsed.y.toLocaleString()} ₫`
                            }
                        }
                    }
                }
            });
        });
});
