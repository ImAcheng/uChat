import strings from './strings.json';
export const el = <T extends HTMLElement = HTMLElement>(id: string) =>
  document.getElementById(id) as T;
export const button = (id: string) => el<HTMLButtonElement>(id);
export const form = (id: string) => el<HTMLFormElement>(id);
export const input = (id: string) => el<HTMLInputElement>(id);
const culture =
  navigator.language === 'zh-TW'
    ? strings['Langs.zh-TW.resx']
    : navigator.language === 'en-US'
      ? strings['Langs.en-US.resx']
      : {};
export const lang: Record<string, string> = {
  ...strings['Langs.resx'],
  ...culture,
};
const codes: Record<string, string> = {
  EMPTY_DATA: 'uname_pwd_empty',
  PWD_FAIL: 'pwd_failed',
  ACC_NOT_FOUND: 'acc_not_found',
  BAD_USERNAME: 'bad_username',
  EXISTED_DATA: 'acc_existed',
  BAD_EMAIL: 'bad_email',
  DB_DIED: 'db_died',
};
export function errorText(error: unknown) {
  const msg = String(error instanceof Error ? error.message : error).replace(
    /^.*?Error invoking remote method .*?: (?:Error: )?/,
    '',
  );
  return (
    lang[codes[msg]] ||
    (/fetch failed|timeout|disconnect|network/i.test(msg)
      ? lang.network_problem
      : msg)
  );
}
export function notify(message: string) {
  const dialog = el<HTMLDialogElement>('notice');
  el('noticeText').textContent = message;
  if (!dialog.open) dialog.showModal();
}
export function actionButton(label: string, className: string) {
  const node = document.createElement('button');
  node.type = 'button';
  node.title = label;
  node.setAttribute('aria-label', label);
  node.className = className;
  return node;
}
