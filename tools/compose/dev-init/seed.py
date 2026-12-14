import json
import os
import sys
import time
import urllib.error
import urllib.parse
import urllib.request

API_BASE_URL = os.getenv('API_BASE_URL', 'http://gateway-web:19000').rstrip('/')
LOGIN_EMAIL = os.getenv('PLAYWRIGHT_LOGIN_EMAIL', 'admin@example.com')
LOGIN_PASSWORD = os.getenv('PLAYWRIGHT_LOGIN_PASSWORD', '123456')


def log(message: str) -> None:
    print(f'[dev-init] {message}', flush=True)


def request_json(method: str, path: str, token: str | None = None, data: dict | None = None):
    url = f'{API_BASE_URL}{path}'
    headers = {}
    body = None
    if token:
        headers['Authorization'] = f'Bearer {token}'
    if data is not None:
        headers['Content-Type'] = 'application/json'
        body = json.dumps(data).encode('utf-8')

    request = urllib.request.Request(url, data=body, headers=headers, method=method)
    with urllib.request.urlopen(request, timeout=30) as response:
        payload = response.read().decode('utf-8').strip()
        if not payload:
            return None
        return json.loads(payload)


def wait_for_login() -> None:
    for _ in range(120):
        try:
            payload = request_json('POST', '/api/app/account/login/email', data={
                'email': LOGIN_EMAIL,
                'password': LOGIN_PASSWORD,
            })
            if payload and payload.get('success'):
                return
        except Exception:
            time.sleep(2)
            continue
        time.sleep(2)
    log('gateway login endpoint did not become ready in time')
    sys.exit(1)


def login() -> str:
    payload = request_json('POST', '/api/app/account/login/email', data={
        'email': LOGIN_EMAIL,
        'password': LOGIN_PASSWORD,
    })
    token = ((payload or {}).get('data') or {}).get('token')
    if not token:
        log('unable to acquire token for initialization')
        sys.exit(1)
    return token


def ensure_config(token: str) -> None:
    payload = request_json('GET', '/api/app/config?keywords=compose-demo-config', token=token)
    items = ((payload or {}).get('data') or {}).get('items', [])
    if not items:
        log('creating demo config')
        request_json('POST', '/api/app/config', token=token, data={
            'configName': 'compose-demo-config',
            'configKey': 'compose.demo.config',
            'configValue': 'enabled',
            'orderNum': 1,
            'remark': 'compose dev init',
        })


def ensure_language(token: str) -> None:
    payload = request_json('GET', '/api/app/language-management?resource=ComposeDemo&culture=en', token=token)
    items = (payload or {}).get('data', [])
    if not any(item.get('key') == 'ComposeDemo.Welcome' for item in items):
        log('creating demo language text')
        request_json('POST', '/api/app/language-management/upsert', token=token, data={
            'resource': 'ComposeDemo',
            'culture': 'en',
            'key': 'ComposeDemo.Welcome',
            'value': 'Compose stack initialized',
        })


def ensure_feature(token: str) -> None:
    payload = request_json('GET', '/api/app/feature-management/definitions', token=token)
    items = (payload or {}).get('data', [])
    if not any(item.get('key') == 'Compose.DemoFeature' for item in items):
        log('creating demo feature definition')
        request_json('POST', '/api/app/feature-management/definitions', token=token, data={
            'key': 'Compose.DemoFeature',
            'name': 'Compose Demo Feature',
            'defaultValue': 'true',
            'description': 'Seeded by compose dev init',
        })


def ensure_notification(token: str) -> None:
    payload = request_json('GET', '/api/app/notification-management?keyword=compose-demo-notification', token=token)
    items = (payload or {}).get('data', [])
    if not any(item.get('title') == 'compose-demo-notification' for item in items):
        log('creating demo notification')
        request_json('POST', '/api/app/notification-management/upsert', token=token, data={
            'title': 'compose-demo-notification',
            'content': 'Compose stack notification seed',
            'type': 'System',
            'isPublished': True,
            'targetScope': 'All',
            'targetUserIds': [],
            'targetRoleNames': [],
        })


def ensure_cms_page(token: str) -> None:
    payload = request_json('GET', '/api/cms/cms-management/pages?keyword=compose-demo-home', token=token)
    items = ((payload or {}).get('data') or {}).get('items', [])
    if not items:
        log('creating demo cms page')
        request_json('POST', '/api/cms/cms-management/pages', token=token, data={
            'title': 'compose-demo-home',
            'slug': 'compose-demo-home',
            'content': 'Compose dev stack initialized',
            'isPublished': True,
        })


def main() -> None:
    log('waiting for gateway login endpoint')
    wait_for_login()
    token = login()
    ensure_config(token)
    ensure_language(token)
    ensure_feature(token)
    ensure_notification(token)
    ensure_cms_page(token)
    log('initialization completed')


if __name__ == '__main__':
    main()
