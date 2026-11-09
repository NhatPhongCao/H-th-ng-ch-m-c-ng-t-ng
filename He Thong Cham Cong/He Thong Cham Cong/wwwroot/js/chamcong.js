(() => {
    const modal = document.getElementById("cameraChamCongModal");
    if (!modal) return;

    const video = document.getElementById("cameraChamCongVideo");
    const canvas = document.getElementById("cameraChamCongCanvas");
    const message = document.getElementById("cameraChamCongMessage");
    const captureButton = document.getElementById("cameraChamCongCapture");
    const tokenForm = document.getElementById("cameraChamCongTokenForm");
    let cameraStream = null;

    const stopCamera = () => {
        if (cameraStream) {
            cameraStream.getTracks().forEach(track => track.stop());
            cameraStream = null;
        }
        video.srcObject = null;
    };

    modal.addEventListener("shown.bs.modal", async () => {
        message.textContent = "Đang khởi động camera...";
        try {
            cameraStream = await navigator.mediaDevices.getUserMedia({
                video: { facingMode: "user" },
                audio: false
            });
            video.srcObject = cameraStream;
            await video.play();
            message.textContent = "Đưa khuôn mặt vào giữa khung hình rồi chọn chụp.";
        } catch (error) {
            message.textContent = "Không thể mở camera. Hãy cấp quyền truy cập và dùng HTTPS hoặc localhost.";
        }
    });

    modal.addEventListener("hidden.bs.modal", stopCamera);

    captureButton.addEventListener("click", async () => {
        if (!video.videoWidth || !video.videoHeight) {
            message.textContent = "Camera chưa sẵn sàng.";
            return;
        }

        captureButton.disabled = true;
        message.textContent = "Đang nhận diện và ghi nhận chấm công...";
        canvas.width = video.videoWidth;
        canvas.height = video.videoHeight;
        canvas.getContext("2d").drawImage(video, 0, 0, canvas.width, canvas.height);

        try {
            const blob = await new Promise(resolve => canvas.toBlob(resolve, "image/jpeg", 0.9));
            if (!blob) {
                throw new Error("Không tạo được ảnh từ camera.");
            }

            const formData = new FormData(tokenForm);
            formData.append("image", blob, "attendance.jpg");
            const response = await fetch(modal.dataset.url, {
                method: "POST",
                headers: { "Accept": "application/json" },
                body: formData
            });
            const result = await response.json();
            message.textContent = result.message || "Không nhận diện được khuôn mặt.";
            if (result.success && result.attendanceStatus) {
                message.textContent += ` — Trạng thái: ${result.attendanceStatus}`;
            }
            if (result.success && typeof result.similarity === "number") {
                message.textContent += ` (độ tương đồng demo: ${result.similarity.toFixed(2)}%)`;
            }
        } catch (error) {
            message.textContent = "Không thể gửi ảnh chấm công. Vui lòng thử lại.";
        } finally {
            captureButton.disabled = false;
        }
    });
})();
