window.downloadFileFromStream = async (fileName, contentType, contentStreamReference) => {
    const arrayBuffer = await contentStreamReference.arrayBuffer();
    const blob = new Blob([arrayBuffer], { type: contentType });
    const url = URL.createObjectURL(blob);
    const anchorElement = document.createElement('a');
    anchorElement.href = url;
    anchorElement.download = fileName ?? '';
    anchorElement.click();
    anchorElement.remove();
    URL.revokeObjectURL(url);
};

window.downloadFile = async (filePath, fileName) => {
    // For file downloads, we need a server endpoint
    // This function is used for class resources and submission attachments
    // The actual download will be handled by the server endpoint
    // For now, we'll try to use the file path directly or create a download link
    // In production, you'd have a proper endpoint that takes filePath and returns the file
    console.warn('downloadFile called with:', filePath, fileName);
    // For now, this is a placeholder - the actual implementation should use a proper endpoint
};

window.downloadFileFromUrl = async (url, fileName) => {
    try {
        const response = await fetch(url);
        if (!response.ok) {
            console.error('Failed to download file:', response.statusText);
            alert('Помилка завантаження файлу.');
            return;
        }
        const blob = await response.blob();
        const blobUrl = URL.createObjectURL(blob);
        const anchorElement = document.createElement('a');
        anchorElement.href = blobUrl;
        anchorElement.download = fileName ?? '';
        anchorElement.click();
        anchorElement.remove();
        URL.revokeObjectURL(blobUrl);
    } catch (error) {
        console.error('Error downloading file:', error);
        alert('Помилка завантаження файлу.');
    }
};

