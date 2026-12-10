import {
  Collapse,
  Drawer,
  IconButton,
  List,
  ListItemButton,
  ListItemIcon,
  ListItemText,
  ListSubheader,
  type SxProps,
  type Theme,
} from "@mui/material";
import MenuIcon from "@mui/icons-material/Menu";
import React, { useContext, type ReactNode } from "react";
import HomeIcon from "@mui/icons-material/HomeRounded";
import FormatListBulletedRoundedIcon from "@mui/icons-material/FormatListBulletedRounded";
import { Link } from "react-router";
import menuItems from '~/utils/menuitems.json';
import { UserContext } from '~/contexts/userContext';

interface MenuItem {
  label: string;
  to?: string;
  completed?: boolean;
  children?: MenuItem[];
  permission?: string;
}

const items: MenuItem[] = menuItems;

function Item(props: {
  children: ReactNode;
  text: string;
  to?: string | null;
  clickAction: () => void;
  sx?: SxProps<Theme>;
  completed?: boolean;
}) {
  return (
    <ListItemButton
      component={Link}
      to={props.to ?? ""}
      onClick={props.clickAction}
      disabled={(props.to == null)}>
      <ListItemIcon sx={{ minWidth: 24 }}>{props.children}</ListItemIcon>
      <ListItemText primary={props.text} sx={{ ...props.sx, ...{ paddingLeft: 2 } }} />
    </ListItemButton>
  );
}

export default function MenuDrawer() {
  const user = useContext(UserContext)?.user;
  const allowed = (item: MenuItem) => !item.permission || !!user?.hasPermission(item.permission);
  const [openDrawer, setOpenDrawer] = React.useState(false);

  const toggleDrawer = (newOpen: boolean) => () => {
    setOpenDrawer(newOpen);
  };

  return (
    <div>
      <IconButton
        size="large"
        edge="start"
        color="inherit"
        aria-label="menu"
        sx={{ mr: 2 }}
        onClick={toggleDrawer(true)}
      >
        <MenuIcon />
      </IconButton>
      <Drawer open={openDrawer} onClose={toggleDrawer(false)}>
        <List dense sx={{ minWidth: 250, paddingBottom: 0 }}>
          <Item completed text="Dashboard" to="/" clickAction={toggleDrawer(false)}>
            <HomeIcon />
          </Item>
          {items.filter(allowed).map((parent) => {
            if (parent.children?.length) {
              const children = parent.children.filter(allowed);
              if (!children.length) return null;
              return (
                <Collapse in key={parent.to ?? parent.label}>
                  <List dense sx={{ paddingY: 0 }}>
                    <ListSubheader sx={{ fontWeight: "bold", lineHeight: 2 }} color="primary" >
                      {parent.label}
                    </ListSubheader>
                    {children.map((child) => {
                      return (
                        <Item key={child.to ?? child.label} completed={child.completed ?? false} text={child.label} to={child.to ?? null} clickAction={toggleDrawer(false)}>
                          <FormatListBulletedRoundedIcon />
                        </Item>);
                    })}
                  </List>
                </Collapse>
              );
            } else {
              return (
                <Item key={parent.to ?? parent.label} text={parent.label} to={parent.to ?? null} clickAction={toggleDrawer(false)}>
                  <FormatListBulletedRoundedIcon />
                </Item>);
            };
          })}
        </List>

      </Drawer>
    </div>
  );
}
