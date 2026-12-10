// oxlint-disable eslint-plugin-unicorn/no-empty-file
// See the Electron documentation for details on how to use preload scripts:
// https://www.electronjs.org/docs/latest/tutorial/process-model#preload-scripts

function startUpCheck() {
    var currentAccountId = localStorage.getItem("accountId");
    
    if (currentAccountId == null) {
        location.assign("pages/login/login.html");
    }
}