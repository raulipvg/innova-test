import { ConfigProvider } from 'antd'
import esES from 'antd/locale/es_ES'
import dayjs from 'dayjs'
import 'dayjs/locale/es'
import React from 'react'
import ReactDOM from 'react-dom/client'
import { App } from './App'
import 'antd/dist/reset.css'
import './styles.css'

dayjs.locale('es')

ReactDOM.createRoot(document.getElementById('root')!).render(
  <React.StrictMode>
    <ConfigProvider locale={esES} theme={{ token: { colorPrimary: '#126b75', borderRadius: 10, fontFamily: 'Inter, system-ui, sans-serif' } }}>
      <App />
    </ConfigProvider>
  </React.StrictMode>,
)
