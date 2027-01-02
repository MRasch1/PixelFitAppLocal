window.pixelFitBarcodeScanner = (() => {
    let stream;
    let animationFrame;
    let scanning = false;

    async function start(videoId, dotNetReference) {
        if (!("BarcodeDetector" in window)) {
            throw new Error("Camera barcode scanning is not supported on this device. Enter the barcode below instead.");
        }

        stop();
        const video = document.getElementById(videoId);
        if (!video || !navigator.mediaDevices?.getUserMedia) {
            throw new Error("Camera access is not available. Enter the barcode below instead.");
        }

        stream = await navigator.mediaDevices.getUserMedia({ video: { facingMode: { ideal: "environment" } }, audio: false });
        video.srcObject = stream;
        await video.play();
        const detector = new BarcodeDetector({ formats: ["ean_13", "ean_8", "upc_a", "upc_e", "itf"] });
        scanning = true;

        const detect = async () => {
            if (!scanning) return;
            try {
                const codes = await detector.detect(video);
                if (codes.length && codes[0].rawValue) {
                    scanning = false;
                    await dotNetReference.invokeMethodAsync("OnBarcodeDetected", codes[0].rawValue);
                    stop();
                    return;
                }
            } catch (error) {
                scanning = false;
                stop();
                await dotNetReference.invokeMethodAsync("OnBarcodeScanError", "The barcode could not be read. Try again or enter it manually.");
                return;
            }
            animationFrame = requestAnimationFrame(detect);
        };

        animationFrame = requestAnimationFrame(detect);
    }

    function stop() {
        scanning = false;
        if (animationFrame) cancelAnimationFrame(animationFrame);
        animationFrame = undefined;
        if (stream) {
            stream.getTracks().forEach(track => track.stop());
            stream = undefined;
        }
        const video = document.getElementById("barcode-video");
        if (video) video.srcObject = null;
    }

    return { start, stop };
})();
