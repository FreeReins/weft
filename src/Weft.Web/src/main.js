import { mount } from 'svelte';
import App from './App.svelte';
import './styles.css';

// Straight into <body>: the layout in styles.css makes the body the app's frame.
mount(App, { target: document.body });
