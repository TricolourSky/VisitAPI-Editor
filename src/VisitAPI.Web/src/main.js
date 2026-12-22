import { mount } from 'svelte';
import App from './App.svelte';
import './app.css';

document.documentElement.classList.toggle('inwin', !!window.chrome?.webview);
mount(App, { target: document.getElementById('app') });
