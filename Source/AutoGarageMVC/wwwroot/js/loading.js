(function() {
  function closeLoader() {
    var loader = document.getElementById('ferrari-loader');
    if (!loader) return;
    
    loader.classList.add('fade-out');
    
    setTimeout(function() {
      loader.style.display = 'none';
      try {
        sessionStorage.setItem('ag_ferrari_loader', '1');
      } catch (e) {}
    }, 800);
  }

  // Nếu người dùng đã vào trong phiên này thì không lặp lại để trải nghiệm web nhanh
  try {
    if (sessionStorage.getItem('ag_ferrari_loader') === '1') {
      var loader = document.getElementById('ferrari-loader');
      if (loader) loader.style.display = 'none';
      return;
    }
  } catch (e) {}

  // Sau khi vẽ logo và hiện chữ xong (khoảng 2.0s), mờ màn hình và mở trang chủ
  window.addEventListener('load', function() {
    setTimeout(closeLoader, 2000);
  });

  // Cơ chế an toàn (Fallback): tối đa 2.6s chắc chắn luôn mở trang
  setTimeout(closeLoader, 2600);
})();
