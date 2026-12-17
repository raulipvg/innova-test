import { Layout, Typography } from 'antd'
import { Link, Outlet } from 'react-router'

const { Header, Content, Footer } = Layout

export function AppLayout() {
  return (
    <Layout className="app-shell">
      <Header className="app-header">
        <Link to="/tickets" className="brand" aria-label="Helpdesk, ir a tickets">
          <span className="brand-mark">H</span>
          <span>Helpdesk</span>
        </Link>
      </Header>
      <Content className="app-content">
        <main id="main-content">
          <Outlet />
        </main>
      </Content>
      <Footer className="app-footer">
        <Typography.Text type="secondary">Helpdesk · Examen Técnico Innova</Typography.Text>
      </Footer>
    </Layout>
  )
}
